using RestoAdmin.Application.Common.Models;
using RestoAdmin.Application.Features.Order;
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
    Task<List<Order>> GetOrdersForDateRangeAndStatus(
        DateTime startUtc,
        DateTime endUtc,
        OrderStatus status,
        CancellationToken ct = default);

    /// <summary>Pedidos con sus ítems en un rango (para analítica).</summary>
    Task<List<Order>> GetForPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken ct = default);
}

public record OrderListItemDto
{
    public Guid Id { get; init; }
    public string ClientName { get; init; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string DeliveryAddress { get; init; } = string.Empty;  
    public List<OrderItemDto> Items { get; init; } = new();       
    public decimal TotalAmount { get; init; }
    public Currency TotalCurrency { get; init; }
    public string? DeliveryZoneName { get; init; }
    public decimal? DeliveryFeeAmount { get; init; }
    public Currency? DeliveryFeeCurrency { get; init; }
    public DeliveryFeeOwner? DeliveryFeeOwner { get; init; }
    public decimal? RestaurantPaymentAmount { get; init; }
    public Currency? RestaurantPaymentCurrency { get; init; }
    public OrderStatus Status { get; init; }
    public DateTime CreationAtLocalTime { get; init; }
    public DateTime DesiredDeliveryTimeAtLocal { get; init; }
    public DateTime? ReadyTimeAtLocal { get; init; }
    public DateTime? CanceledTimeAtLocal { get; init; }

}