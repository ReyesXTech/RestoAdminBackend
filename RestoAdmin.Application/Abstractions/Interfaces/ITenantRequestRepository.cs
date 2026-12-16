using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Abstractions.Interfaces;

public interface ITenantRequestRepository
{
    Task CreateAsync(TenantRequest request, CancellationToken ct = default);

    Task<TenantRequest?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<TenantRequest>> GetAllAsync(CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);
}
