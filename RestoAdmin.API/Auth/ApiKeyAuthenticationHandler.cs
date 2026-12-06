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
/// Cambio clave respecto a la versión anterior: la clave ya no es un valor global
/// en el .env, sino una fila de <c>TenantApiKeys</c>. Eso permite saber A QUÉ
/// RESTAURANTE pertenece el bot que llama, y ese tenant viaja en un claim para que
/// el middleware lo use y el filtro global haga el resto.
///
/// Compatibilidad: si la clave no está en la tabla pero coincide con el
/// <c>ApiKey</c> de configuración (el AGENT_API_KEY histórico), se acepta como
/// llave del tenant por defecto. Así el bot sigue funcionando sin tocar n8n
/// mientras se hace la migración. Esa rama debería desaparecer.
/// </summary>
public class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "ApiKey";
    public const string HeaderName = "X-Api-Key";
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

        try
        {
            var repository = Context.RequestServices.GetRequiredService<ITenantApiKeyRepository>();
            var hash = TenantApiKey.HashKey(providedKey);

            var record = await repository.FindActiveByHashAsync(hash, Context.RequestAborted);

            if (record is not null)
            {
                tenantId = record.TenantId;
            }
            else
            {
                // ── Compatibilidad con la llave global heredada ──────────────
                var configuredKey = Context.RequestServices
                    .GetRequiredService<IConfiguration>()["ApiKey"];

                if (string.IsNullOrEmpty(configuredKey) || !FixedTimeEquals(configuredKey, providedKey))
                    return AuthenticateResult.Fail("API Key inválida.");

                tenantId = DefaultTenant.Id;

                // Solo avisamos una vez para no inundar los logs en cada mensaje.
                if (Interlocked.Exchange(ref _legacyKeyWarningLogged, 1) == 0)
                {
                    Logger.LogWarning(
                        "El bot está usando la API key global (heredada). Se asigna al tenant '{Slug}'. " +
                        "Conviene moverla a la tabla TenantApiKeys y retirar la clave del .env.",
                        DefaultTenant.Slug);
                }
            }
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
            new Claim("auth_type", "api_key"),
            // Este claim es lo que permite al middleware resolver el restaurante.
            new Claim(TenantIdClaim, tenantId.ToString())
        };

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return AuthenticateResult.Success(ticket);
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
