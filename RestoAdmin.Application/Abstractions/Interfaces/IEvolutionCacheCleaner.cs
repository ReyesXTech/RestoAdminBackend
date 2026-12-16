namespace RestoAdmin.Application.Abstractions.Interfaces;

/// <summary>
/// Limpia las claves de Redis que Evolution deja atrás cuando se elimina una
/// instancia. Evolution borra la instancia y la sesión, pero su limpieza no
/// alcanza el hash de autenticación ni los marcadores de Baileys si la fila ya
/// no existe en Postgres.
/// </summary>
public interface IEvolutionCacheCleaner
{
    Task CleanupInstanceAsync(string? instanceId, string instanceName, CancellationToken ct = default);
}
