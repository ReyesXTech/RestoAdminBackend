using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Abstractions.Interfaces;

/// <summary>
/// Acceso a la tabla <c>Tenants</c>.
///
/// Importante: <c>Tenant</c> NO es una entidad de tenant (no implementa
/// <c>ITenantEntity</c>), así que estas consultas no pasan por el filtro global.
/// Eso es justo lo que necesitamos: resolver un slug a un TenantId ocurre
/// **antes** de saber cuál es el tenant.
/// </summary>
public interface ITenantRepository
{
    Task<Tenant?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<Tenant?> GetBySlugAsync(string slug, CancellationToken ct = default);

    /// <summary>Todos los restaurantes. Lo usa el login para su fallback de un solo tenant.</summary>
    Task<IReadOnlyList<Tenant>> GetAllAsync(CancellationToken ct = default);

    Task<Guid?> GetIdBySlugAsync(string slug, CancellationToken ct = default);

    Task<bool> SlugExistsAsync(string slug, CancellationToken ct = default);

    Task AddAsync(Tenant tenant, CancellationToken ct = default);

    Task UpdateAsync(Tenant tenant, CancellationToken ct = default);
}
