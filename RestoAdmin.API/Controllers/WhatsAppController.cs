using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.API.Controllers;

/// <summary>
/// Panel de WhatsApp del restaurante.
///
/// Modelo de estados (la fuente de verdad es Evolution):
/// <list type="bullet">
///   <item><c>none</c>: el restaurante no tiene instancia en Evolution (solo se puede conectar).</item>
///   <item><c>disconnected</c>: la instancia existe pero está cerrada (reconectar o eliminar).</item>
///   <item><c>waiting</c>: hay una sesión esperando que se escanee el QR (regenerar o cancelar).</item>
///   <item><c>connected</c>: el número está vinculado (desconectar).</item>
/// </list>
///
/// <c>GET status</c> no tiene efectos en Evolution: solo lee y sincroniza la caché local.
/// </summary>
[Authorize]
public class WhatsAppController : ApiControllerBase
{
    private const string StateNone = "none";
    private const string StateDisconnected = "disconnected";
    private const string StateWaiting = "waiting";
    private const string StateConnected = "connected";
    private const string StateError = "error";

    private readonly ApplicationDbContext _db;
    private readonly ITenantProvider _tenantProvider;
    private readonly IEvolutionClient _evolution;
    private readonly IEvolutionCacheCleaner _cacheCleaner;
    private readonly ILogger<WhatsAppController> _logger;

    public WhatsAppController(
        ApplicationDbContext db,
        ITenantProvider tenantProvider,
        IEvolutionClient evolution,
        IEvolutionCacheCleaner cacheCleaner,
        ILogger<WhatsAppController> logger)
    {
        _db = db;
        _tenantProvider = tenantProvider;
        _evolution = evolution;
        _cacheCleaner = cacheCleaner;
        _logger = logger;
    }

    [HttpGet("status")]
    public async Task<ActionResult<WhatsAppStatusResponse>> Status(CancellationToken ct)
    {
        var tenantId = _tenantProvider.TenantId;
        if (tenantId is null) return Unauthorized();

        var instance = await _db.WhatsAppInstances
            .FirstOrDefaultAsync(i => i.TenantId == tenantId.Value, ct);

        if (instance is null) return Ok(NoneStatus());

        return Ok(await ReadStatusAsync(instance, ct));
    }

    /// <summary>QR vigente mientras se espera el escaneo.</summary>
    [HttpGet("qr")]
    public async Task<ActionResult<WhatsAppQrResponse>> Qr(CancellationToken ct)
    {
        var tenantId = _tenantProvider.TenantId;
        if (tenantId is null) return Unauthorized();

        var instance = await _db.WhatsAppInstances
            .FirstOrDefaultAsync(i => i.TenantId == tenantId.Value, ct);

        if (instance is null)
            return NotFound(new { detail = "Todavía no hay una conexión de WhatsApp." });

        try
        {
            var live = await _evolution.TryGetStateAsync(instance.InstanceName, ct);
            if (live is null)
                return NotFound(new { detail = "La instancia de WhatsApp ya no existe." });

            if (IsOpen(live))
                return Conflict(new { detail = "El número ya está conectado." });

            // Solo se pide el QR si la sesión está esperando escaneo. Si está
            // cerrada, pedirlo abriría un socket nuevo (y repetido crea varios
            // clientes que se pisan entre sí).
            if (!IsConnecting(live))
                return Conflict(new { detail = "La sesión expiró. Pulsa «Regenerar código»." });

            var qr = await _evolution.ConnectAsync(instance.InstanceName, ct);

            if (string.IsNullOrWhiteSpace(qr.Base64))
                return StatusCode(
                    StatusCodes.Status502BadGateway,
                    new { detail = "WhatsApp no devolvió un código QR. Prueba a regenerarlo." });

            if (instance.Status != WhatsAppInstanceStatus.Qr)
            {
                instance.MarkQr();
                await _db.SaveChangesAsync(ct);
            }

            return Ok(new WhatsAppQrResponse(qr.Base64, qr.Code, qr.PairingCode));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo obtener el QR de {Instance}.", instance.InstanceName);
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { detail = "No pudimos generar el código QR. Inténtalo de nuevo." });
        }
    }

    /// <summary>
    /// Conectar o reconectar. Si hay un intento a medias, lo limpia y genera un
    /// QR nuevo (es lo mismo que usa el botón «Regenerar»).
    /// </summary>
    [HttpPost("connect")]
    public async Task<ActionResult<WhatsAppStatusResponse>> Connect([FromQuery] bool fresh, CancellationToken ct)
    {
        var tenantId = _tenantProvider.TenantId;
        if (tenantId is null) return Unauthorized();

        var instance = await GetOrCreateAsync(tenantId.Value, ct);

        try
        {
            var live = await _evolution.TryGetStateAsync(instance.InstanceName, ct);

            if (live is not null && IsOpen(live))
            {
                await SyncStatusAsync(instance, WhatsAppInstanceStatus.Connected, live.PhoneNumber, ct);
                return Ok(new WhatsAppStatusResponse(
                    StateConnected, true, true, instance.PhoneNumber, null, null, null));
            }

            EvolutionQr? qr;

            // Con la instancia esperando escaneo, Evolution devuelve el QR vigente
            // al instante. Con fresh=true (Regenerar) se recrea la instancia para
            // obtener un código realmente nuevo.
            if (!fresh && live is not null && IsConnecting(live))
            {
                qr = await _evolution.ConnectAsync(instance.InstanceName, ct);
            }
            else
            {
                qr = await CreateFreshInstanceAsync(instance, tenantId.Value, ct);
            }

            if (string.IsNullOrWhiteSpace(qr?.Base64))
            {
                // Evolution devuelve el create a los ~5 s fijos; a veces el QR
                // llega un poco después. Se espera unos segundos a que aparezca.
                qr = await WaitForQrAsync(instance.InstanceName, attempts: 20, ct);
            }

            if (string.IsNullOrWhiteSpace(qr?.Base64))
                return StatusCode(
                    StatusCodes.Status502BadGateway,
                    new { detail = "WhatsApp no devolvió un código QR. Inténtalo de nuevo." });

            instance.MarkQr();
            await _db.SaveChangesAsync(ct);

            return Ok(new WhatsAppStatusResponse(
                StateWaiting, false, true, null, qr.Base64, qr.Code, null));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo conectar {Instance}.", instance.InstanceName);
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { detail = "No pudimos conectar con WhatsApp. Inténtalo de nuevo." });
        }
    }

    /// <summary>Cancela la espera del QR y deja todo limpio para reconectarse.</summary>
    [HttpPost("cancel")]
    public async Task<IActionResult> Cancel(CancellationToken ct)
    {
        var tenantId = _tenantProvider.TenantId;
        if (tenantId is null) return Unauthorized();

        var instance = await _db.WhatsAppInstances
            .FirstOrDefaultAsync(i => i.TenantId == tenantId.Value, ct);

        if (instance is null) return NoContent();

        if (!await CloseAndDeleteAsync(instance.InstanceName, ct))
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { detail = "No pudimos cancelar la conexión. Inténtalo de nuevo." });
        }

        _db.WhatsAppInstances.Remove(instance);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>
    /// Botón de refrescar: limpia restos de intentos anteriores. Si hay una
    /// instancia que no está conectada, la elimina del todo.
    /// </summary>
    [HttpPost("cleanup")]
    public async Task<ActionResult<WhatsAppStatusResponse>> Cleanup(CancellationToken ct)
    {
        var tenantId = _tenantProvider.TenantId;
        if (tenantId is null) return Unauthorized();

        var instance = await _db.WhatsAppInstances
            .FirstOrDefaultAsync(i => i.TenantId == tenantId.Value, ct);

        if (instance is null) return Ok(NoneStatus());

        try
        {
            var live = await _evolution.TryGetStateAsync(instance.InstanceName, ct);

            if (live is not null && IsOpen(live))
                return Ok(await ReadStatusAsync(instance, ct));

            if (!await CloseAndDeleteAsync(instance.InstanceName, ct))
            {
                return StatusCode(
                    StatusCodes.Status502BadGateway,
                    new { detail = "No pudimos limpiar la conexión anterior." });
            }

            _db.WhatsAppInstances.Remove(instance);
            await _db.SaveChangesAsync(ct);
            return Ok(NoneStatus());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo limpiar la instancia {Instance}.", instance.InstanceName);
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { detail = "No pudimos limpiar la conexión anterior." });
        }
    }

    /// <summary>
    /// Desconecta y elimina la conexión: cierra la sesión (si se puede), borra la
    /// instancia en Evolution y elimina el registro local. Queda todo limpio para
    /// volver a conectar con un QR nuevo.
    /// </summary>
    [HttpDelete("disconnect")]
    public async Task<IActionResult> Disconnect(CancellationToken ct)
    {
        var tenantId = _tenantProvider.TenantId;
        if (tenantId is null) return Unauthorized();

        var instance = await _db.WhatsAppInstances
            .FirstOrDefaultAsync(i => i.TenantId == tenantId.Value, ct);

        if (instance is null) return NoContent();

        var name = instance.InstanceName;

        if (!await CloseAndDeleteAsync(name, ct))
        {
            _logger.LogWarning("No se pudo eliminar {Instance} al desconectar.", name);
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { detail = "No pudimos desconectar el número. Inténtalo de nuevo." });
        }

        _db.WhatsAppInstances.Remove(instance);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Conexión de WhatsApp desconectada y eliminada: {Instance}.", name);
        return NoContent();
    }

    /// <summary>
    /// Elimina la instancia de Evolution. Devuelve <c>deleted: false</c> si no
    /// había ninguna instancia (para que la UI no diga “eliminada” sin motivo).
    /// </summary>
    [HttpDelete("instance")]
    public async Task<ActionResult<DeleteInstanceResponse>> DeleteInstance(CancellationToken ct)
    {
        var tenantId = _tenantProvider.TenantId;
        if (tenantId is null) return Unauthorized();

        var instance = await _db.WhatsAppInstances
            .FirstOrDefaultAsync(i => i.TenantId == tenantId.Value, ct);

        if (instance is null) return Ok(new DeleteInstanceResponse(false));

        try
        {
            var live = await _evolution.TryGetStateAsync(instance.InstanceName, ct);

            if (live is null)
            {
                _db.WhatsAppInstances.Remove(instance);
                await _db.SaveChangesAsync(ct);
                return Ok(new DeleteInstanceResponse(false));
            }

            if (!await CloseAndDeleteAsync(instance.InstanceName, ct))
            {
                return StatusCode(
                    StatusCodes.Status502BadGateway,
                    new { detail = "No pudimos eliminar la conexión. Inténtalo de nuevo." });
            }

            _db.WhatsAppInstances.Remove(instance);
            await _db.SaveChangesAsync(ct);

            _logger.LogInformation("Instancia {Instance} eliminada por el usuario.", instance.InstanceName);
            return Ok(new DeleteInstanceResponse(true));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo eliminar la instancia {Instance}.", instance.InstanceName);
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { detail = "No pudimos eliminar la conexión. Inténtalo de nuevo." });
        }
    }

    private async Task<WhatsAppStatusResponse> ReadStatusAsync(WhatsAppInstance instance, CancellationToken ct)
    {
        EvolutionInstanceState? live;
        try
        {
            live = await _evolution.TryGetStateAsync(instance.InstanceName, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo consultar Evolution para {Instance}.", instance.InstanceName);
            return new WhatsAppStatusResponse(
                StateError, false, false, instance.PhoneNumber, null, null,
                "No pudimos consultar WhatsApp. Inténtalo de nuevo.");
        }

        if (live is null)
        {
            await SyncStatusAsync(instance, WhatsAppInstanceStatus.Disconnected, null, ct);
            return NoneStatus();
        }

        if (IsOpen(live))
        {
            await SyncStatusAsync(instance, WhatsAppInstanceStatus.Connected, live.PhoneNumber, ct);
            return new WhatsAppStatusResponse(
                StateConnected, true, true, instance.PhoneNumber, null, null, null);
        }

        if (IsConnecting(live))
        {
            await SyncStatusAsync(instance, WhatsAppInstanceStatus.Qr, null, ct);
            return new WhatsAppStatusResponse(StateWaiting, false, true, null, null, null, null);
        }

        await SyncStatusAsync(instance, WhatsAppInstanceStatus.Disconnected, null, ct);
        return new WhatsAppStatusResponse(StateDisconnected, false, true, null, null, null, null);
    }

    private async Task SyncStatusAsync(
        WhatsAppInstance instance,
        WhatsAppInstanceStatus status,
        string? phoneNumber,
        CancellationToken ct)
    {
        var phoneChanged = phoneNumber is null
            ? instance.PhoneNumber is not null && status == WhatsAppInstanceStatus.Disconnected
            : instance.PhoneNumber != phoneNumber;

        if (instance.Status == status && !phoneChanged)
            return;

        switch (status)
        {
            case WhatsAppInstanceStatus.Connected:
                instance.MarkConnected(phoneNumber);
                break;
            case WhatsAppInstanceStatus.Qr:
                instance.MarkQr();
                break;
            default:
                instance.MarkDisconnected(forgetPhone: true);
                break;
        }

        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Crea una instancia nueva con un nombre nuevo y devuelve su QR. Reintentar
    /// sobre el nombre de una instancia cerrada deja a Evolution sin responder.
    /// </summary>
    private async Task<EvolutionQr?> CreateFreshInstanceAsync(
        WhatsAppInstance instance,
        Guid tenantId,
        CancellationToken ct)
    {
        var newName = await BuildFreshInstanceNameAsync(tenantId, ct);

        if (!string.Equals(instance.InstanceName, newName, StringComparison.OrdinalIgnoreCase))
        {
            await CloseAndDeleteAsync(instance.InstanceName, ct);

            instance.Rename(newName);
            await _db.SaveChangesAsync(ct);
        }

        // Igual que el Manager: crear pidiendo el QR en la misma llamada.
        var qr = await _evolution.CreateAsync(newName, ct);

        if (qr?.Base64 is not null)
            return qr;

        if (!await WaitUntilExistsAsync(newName, attempts: 15, ct))
            return null;

        return await _evolution.ConnectAsync(newName, ct);
    }

    /// <summary>
    /// Cierra la sesión antes de borrar la instancia. Si se borra una instancia que
    /// está conectando, Evolution deja el socket vivo y se pone a reconectarlo; esos
    /// clientes zombis son los que luego bloquean las conexiones nuevas.
    /// </summary>
    private async Task<bool> CloseAndDeleteAsync(string instanceName, CancellationToken ct)
    {
        string? instanceId = null;

        try
        {
            instanceId = await _evolution.GetInstanceIdAsync(instanceName, ct);
            var live = await _evolution.TryGetStateAsync(instanceName, ct);

            if (live is not null && !IsClosed(live))
            {
                try
                {
                    await _evolution.LogoutAsync(instanceName, ct);
                }
                catch (Exception ex)
                {
                    // El logout de Evolution devuelve 500 a veces; el delete lo resuelve.
                    _logger.LogInformation(ex, "El logout previo de {Instance} falló.", instanceName);
                }

                await WaitUntilClosedAsync(instanceName, attempts: 3, ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogInformation(ex, "No se pudo cerrar {Instance} antes de borrarla.", instanceName);
        }

        try
        {
            await _evolution.DeleteAsync(instanceName, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo borrar la instancia {Instance}.", instanceName);
        }

        // Confirmar que Evolution ya no la conoce.
        var deleted = false;
        for (var attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                if (await _evolution.TryGetStateAsync(instanceName, ct) is null)
                {
                    deleted = true;
                    break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogInformation(ex, "No se pudo verificar el borrado de {Instance}.", instanceName);
            }

            await Task.Delay(TimeSpan.FromMilliseconds(400), ct);
        }

        if (deleted)
        {
            // Evolution no borra su hash de autenticación ni los marcadores de
            // Baileys en Redis cuando la instancia ya no está en Postgres.
            await _cacheCleaner.CleanupInstanceAsync(instanceId, instanceName, ct);
        }

        return deleted;
    }

    /// <summary>
    /// Espera a que Evolution tenga el QR disponible. Solo pide el QR mientras la
    /// instancia está en <c>connecting</c>: así no abre sockets nuevos.
    /// </summary>
    private async Task<EvolutionQr?> WaitForQrAsync(string instanceName, int attempts, CancellationToken ct)
    {
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            await Task.Delay(TimeSpan.FromSeconds(1), ct);

            try
            {
                var live = await _evolution.TryGetStateAsync(instanceName, ct);
                if (live is null || IsClosed(live))
                    return null;

                var qr = await _evolution.ConnectAsync(instanceName, ct);
                if (!string.IsNullOrWhiteSpace(qr.Base64))
                    return qr;
            }
            catch (Exception ex)
            {
                _logger.LogInformation(ex, "Esperando el QR de {Instance}...", instanceName);
            }
        }

        return null;
    }

    private async Task<string> BuildFreshInstanceNameAsync(Guid tenantId, CancellationToken ct)
    {
        var slug = await _db.Tenants
            .Where(t => t.Id == tenantId)
            .Select(t => t.Slug)
            .FirstOrDefaultAsync(ct) ?? "restaurante";

        var suffix = Guid.NewGuid().ToString("N")[..4];
        var name = $"{slug}-{suffix}";

        return name.Length > WhatsAppInstance.MaxInstanceNameLength
            ? name[..WhatsAppInstance.MaxInstanceNameLength]
            : name;
    }

    private async Task<bool> WaitUntilExistsAsync(string instanceName, int attempts, CancellationToken ct)
    {
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            if (await _evolution.TryGetStateAsync(instanceName, ct) is not null)
                return true;

            await Task.Delay(TimeSpan.FromMilliseconds(400), ct);
        }

        return false;
    }

    private async Task<bool> WaitUntilClosedAsync(string instanceName, int attempts, CancellationToken ct)
    {
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            await Task.Delay(TimeSpan.FromSeconds(1), ct);

            var state = await _evolution.TryGetStateAsync(instanceName, ct);
            if (state is null || IsClosed(state))
                return true;
        }

        return false;
    }

    private async Task<WhatsAppInstance> GetOrCreateAsync(Guid tenantId, CancellationToken ct)
    {
        var instance = await _db.WhatsAppInstances
            .FirstOrDefaultAsync(i => i.TenantId == tenantId, ct);

        if (instance is not null) return instance;

        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct)
            ?? throw new InvalidOperationException("El restaurante no existe.");

        instance = new WhatsAppInstance(tenant.Slug);
        _db.WhatsAppInstances.Add(instance);
        await _db.SaveChangesAsync(ct);
        return instance;
    }

    private static WhatsAppStatusResponse NoneStatus()
        => new(StateNone, false, false, null, null, null, null);

    private static bool IsOpen(EvolutionInstanceState state)
        => string.Equals(state.State, "open", StringComparison.OrdinalIgnoreCase);

    private static bool IsConnecting(EvolutionInstanceState state)
        => string.Equals(state.State, "connecting", StringComparison.OrdinalIgnoreCase);

    private static bool IsClosed(EvolutionInstanceState state)
        => string.Equals(state.State, "close", StringComparison.OrdinalIgnoreCase)
           || string.Equals(state.State, "disconnected", StringComparison.OrdinalIgnoreCase);
}

public record WhatsAppStatusResponse(
    string State,
    bool Connected,
    bool HasInstance,
    string? PhoneNumber,
    string? QrBase64,
    string? QrCode,
    string? Error
);

public record WhatsAppQrResponse(string? QrBase64, string? QrCode, string? PairingCode);

public record DeleteInstanceResponse(bool Deleted);
