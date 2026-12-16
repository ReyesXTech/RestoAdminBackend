using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace RestoAdmin.API.Auth;

/// <summary>
/// Autenticación del bot (cabecera X-Api-Key).
///
/// Dos formas de llave:
///
///  1. **Llave por restaurante** (tabla <c>TenantApiKeys</c>): identifica a un
///     restaurante concreto. Es la que debe usar cualquier integración de un cliente.
///
///  2. **Llave de servicio** (la global del `.env`, heredada): identifica al
///     *servicio bot*, no a un restaurante. Con ella, el restaurante se indica en
///     la cabecera <c>X-Tenant-Id</c>, que el workflow resuelve a partir de la
///     instancia de Evolution que recibió el mensaje.
///
/// Por qué hace falta la segunda: n8n usa **un solo workflow compartido** y las
/// credenciales son estáticas por nodo. No puede elegir una API key distinta en
/// cada ejecución, así que la llave identifica al servicio y el tenant viaja en
/// una cabecera. Sin esto haría falta un workflow por restaurante (N copias que
/// actualizar) o guardar las llaves en claro en la base para que n8n las lea.
///
/// La cabecera <c>X-Tenant-Id</c> NUNCA se acepta sola: solo se mira después de
/// validar la llave de servicio. Si viniera sin autenticación, cualquiera podría
/// decir "soy el restaurante X".
/// </summary>
public class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "ApiKey";
    public const string HeaderName = "X-Api-Key";
    public const string TenantIdHeader = "X-Tenant-Id";
    public const string TenantIdClaim = "tenant_id";

    private static int _legacyKeyWarningLogged;

    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : base(options, logger, encoder)
    {
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var headerValues))
            return AuthenticateResult.NoResult();

        var providedKey = headerValues.ToString();
        if (string.IsNullOrWhiteSpace(providedKey))
            return AuthenticateResult.NoResult();

        Guid tenantId;
        bool isServiceKey;

        try
        {
            var repository = Context.RequestServices.GetRequiredService<ITenantApiKeyRepository>();
            var hash = TenantApiKey.HashKey(providedKey);

            // La llave de servicio se comprueba PRIMERO.
            //
            // Es la del workflow compartido y debe poder actuar en nombre de
            // cualquier restaurante (el tenant llega en la cabecera). Si se mirara
            // primero la tabla y la llave estuviera registrada como llave de un
            // tenant, quedaría atada a ese restaurante y perdería esa capacidad.
            var configuredKey = Context.RequestServices.GetRequiredService<IConfiguration>()["ApiKey"];
            isServiceKey = !string.IsNullOrEmpty(configuredKey) && FixedTimeEquals(configuredKey, providedKey);

            if (isServiceKey)
            {
                // Sin cabecera se asume el tenant histórico: así el bot actual,
                // que todavía no la manda, sigue funcionando igual que antes.
                tenantId = DefaultTenant.Id;

                if (Interlocked.Exchange(ref _legacyKeyWarningLogged, 1) == 0)
                {
                    Logger.LogInformation(
                        "El bot está usando la llave de servicio. El restaurante se toma de la cabecera {Header}.",
                        TenantIdHeader);
                }
            }
            else
            {
                var record = await repository.FindActiveByHashAsync(hash, Context.RequestAborted);

                if (record is null)
                    return AuthenticateResult.Fail("API Key inválida.");

                tenantId = record.TenantId;
            }

            var headerResult = await ResolveTenantHeaderAsync(tenantId, isServiceKey);
            if (headerResult.Failure is not null)
                return headerResult.Failure;

            tenantId = headerResult.TenantId;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error al validar la API key contra la base de datos.");
            return AuthenticateResult.Fail("No se pudo validar la API key.");
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, "ApiAgent"),
            new Claim(ClaimTypes.Role, "ApiAgent"),
            new Claim("auth_type", isServiceKey ? "service_api_key" : "api_key"),
            // Este claim es lo que permite al middleware resolver el restaurante.
            new Claim(TenantIdClaim, tenantId.ToString())
        };

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return AuthenticateResult.Success(ticket);
    }

    /// <summary>
    /// Aplica la cabecera <c>X-Tenant-Id</c> si viene.
    /// Devuelve el tenant definitivo o un fallo de autenticación.
    /// </summary>
    private async Task<(Guid TenantId, AuthenticateResult? Failure)> ResolveTenantHeaderAsync(
        Guid keyTenantId,
        bool isServiceKey)
    {
        var headerValue = Request.Headers[TenantIdHeader].ToString();

        // Sin cabecera: manda la llave (compatibilidad total con el bot actual).
        if (string.IsNullOrWhiteSpace(headerValue))
            return (keyTenantId, null);

        if (!Guid.TryParse(headerValue, out var requested) || requested == Guid.Empty)
            return (keyTenantId, AuthenticateResult.Fail($"Cabecera {TenantIdHeader} inválida."));

        if (!isServiceKey)
        {
            // Una llave de restaurante no puede actuar en nombre de otro.
            return requested == keyTenantId
                ? (keyTenantId, null)
                : (keyTenantId, AuthenticateResult.Fail(
                    "La API key no pertenece al restaurante indicado en la cabecera."));
        }

        // Llave de servicio: hay que comprobar que el restaurante existe de verdad.
        var tenants = Context.RequestServices.GetRequiredService<ITenantRepository>();
        var tenant = await tenants.GetByIdAsync(requested, Context.RequestAborted);

        return tenant is null
            ? (keyTenantId, AuthenticateResult.Fail(
                $"No existe ningún restaurante con el Id indicado en {TenantIdHeader}."))
            : (requested, null);
    }

    /// <summary>
    /// Comparación en tiempo constante: con un Equals normal, el tiempo de respuesta
    /// filtra cuántos caracteres iniciales acertaste.
    /// </summary>
    private static bool FixedTimeEquals(string expected, string provided)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var providedBytes = Encoding.UTF8.GetBytes(provided);

        return expectedBytes.Length == providedBytes.Length
               && CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }
}
