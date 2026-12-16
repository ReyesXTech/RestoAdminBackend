namespace RestoAdmin.Application.Abstractions.Interfaces;

public record EvolutionQr(
    string InstanceName,
    string? Base64,
    string? Code,
    string? PairingCode
);

public record EvolutionInstanceState(
    string InstanceName,
    string State,
    string? PhoneNumber
);

public interface IEvolutionClient
{
    /// <summary>
    /// Crea la instancia si no existe y deja configurado el webhook hacia n8n.
    /// Pide el QR en la misma llamada (como el Manager): si Evolution lo genera
    /// a tiempo, se devuelve aquí y se evita el connect posterior.
    /// </summary>
    Task<EvolutionQr?> CreateAsync(string instanceName, CancellationToken ct = default);

    /// <summary>
    /// Pide el QR. Si la instancia está en <c>connecting</c> devuelve el código
    /// vigente; si está en <c>close</c> arranca una sesión nueva.
    /// </summary>
    Task<EvolutionQr> ConnectAsync(string instanceName, CancellationToken ct = default);

    /// <summary>
    /// Estado actual de la instancia. Devuelve <c>null</c> si Evolution no conoce
    /// la instancia (404).
    /// </summary>
    Task<EvolutionInstanceState?> TryGetStateAsync(string instanceName, CancellationToken ct = default);

    Task RestartAsync(string instanceName, CancellationToken ct = default);

    /// <summary>
    /// Cierra la sesión del número y borra las credenciales, pero mantiene la
    /// instancia y su configuración. Devuelve <c>false</c> si Evolution no la
    /// conocía.
    /// </summary>
    Task<bool> LogoutAsync(string instanceName, CancellationToken ct = default);

    /// <summary>
    /// Id interno de la instancia en Evolution (lo usa la caché de Redis). Devuelve
    /// <c>null</c> si no existe.
    /// </summary>
    Task<string?> GetInstanceIdAsync(string instanceName, CancellationToken ct = default);

    /// <summary>
    /// Elimina la instancia de Evolution con todos sus datos de WhatsApp.
    /// </summary>
    Task DeleteAsync(string instanceName, CancellationToken ct = default);
}
