using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Abstractions.Interfaces;

public interface IOrderStatusHistoryRepository
{
    Task AddAsync(OrderStatusHistory entry, CancellationToken ct = default);

    Task<IReadOnlyList<OrderStatusHistory>> GetByOrderAsync(Guid orderId, CancellationToken ct = default);
}
