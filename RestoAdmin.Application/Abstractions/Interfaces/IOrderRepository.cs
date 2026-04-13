using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Application.Abstractions.Interfaces;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<PagedResult<OrderListItemDto>> GetOrdersAsync(
        int page,
        int pageSize,
        DateTime? fromDate,
        DateTime? toDate,
        string? searchTerm,
        OrderStatus? status,
        bool? onlyTodayPendingReady = null,
        CancellationToken ct = default);

    Task<Guid> CreateAsync(Order order, CancellationToken ct = default);
    Task UpdateAsync(Order order, CancellationToken ct = default);
}

public record OrderListItemDto
{
    public Guid Id { get; init; }
    public string ClientName { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string FormattedAddress { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public OrderStatus Status { get; init; }
    public DateTime OrderTimeUtc { get; init; }
    public DateTime DesiredDeliveryTimeUtc { get; init; }
}