using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Abstractions.Interfaces;

public interface ITenantApiKeyRepository
{
    /// <summary>
    /// Busca una API key activa por su hash. Devuelve la entidad (con su TenantId).
    ///
    /// Ojo: se ejecuta ANTES de que el tenant esté resuelto (es justo lo que lo
    /// resuelve), así que internamente ignora el filtro global.
    /// </summary>
    Task<TenantApiKey?> FindActiveByHashAsync(string keyHash, CancellationToken ct = default);

    Task<bool> ExistsAsync(Guid tenantId, string keyHash, CancellationToken ct = default);

    Task<List<TenantApiKey>> GetByTenantAsync(Guid tenantId, CancellationToken ct = default);

    Task AddAsync(TenantApiKey apiKey, CancellationToken ct = default);
}
