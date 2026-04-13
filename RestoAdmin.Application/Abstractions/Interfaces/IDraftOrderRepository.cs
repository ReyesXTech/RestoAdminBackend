using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Abstractions.Interfaces;

public interface IDraftOrderRepository
{
    Task<DraftOrder?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Guid> CreateAsync(DraftOrder draft, CancellationToken ct = default);
    Task UpdateAsync(DraftOrder draft, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<DraftOrder>> GetExpiredAsync(DateTime olderThan, CancellationToken ct = default);
}