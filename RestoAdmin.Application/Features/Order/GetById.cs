using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Application.Features.Order;

public record GetOrderByIdQuery(Guid Id) : IRequest<OrderDetailResponse>;

public record OrderStatusHistoryDto(
    OrderStatus FromStatus,
    OrderStatus ToStatus,
    string? Note,
    DateTime ChangedAtLocalTime
);

public record OrderDetailResponse(
    Guid Id,
    Guid CustomerId,
    string ClientName,
    string Phone,
    string FormattedDeliveryAddress,
    AddressDto DeliveryAddress,
    List<OrderItemDto> Items,
    decimal TotalAmount,
    Currency TotalCurrency,
    string? DeliveryZoneName,
    decimal? DeliveryFeeAmount,
    Currency? DeliveryFeeCurrency,
    DeliveryFeeOwner? DeliveryFeeOwner,
    decimal RestaurantPaymentAmount,
    Currency RestaurantPaymentCurrency,
    OrderStatus Status,
    DateTime CreationAtLocalTime,
    DateTime DesiredDeliveryTimeAtLocal,
    DateTime? ReadyTimeAtLocal,
    DateTime? CanceledTimeAtLocal,
    string? CancelReason,
    string? InternalNote,
    List<OrderStatusHistoryDto> StatusHistory
);


public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDetailResponse>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderStatusHistoryRepository _historyRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public GetOrderByIdQueryHandler(
        IOrderRepository orderRepository,
        IOrderStatusHistoryRepository historyRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _orderRepository = orderRepository;
        _historyRepository = historyRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<OrderDetailResponse> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.Id, cancellationToken);
        if (order is null)
            throw new NotFoundException(nameof(Order), request.Id);

        var items = order.Items.Select(i => new OrderItemDto(
            i.ProductId,
            i.ProductName,
            i.Quantity,
            i.UnitPrice.Amount,
            i.UnitPrice.Currency,
            i.CalculateSubtotal().Amount,
            i.CalculateSubtotal().Currency
        )).ToList();

        var history = await _historyRepository.GetByOrderAsync(order.Id, cancellationToken);
        var historyDto = history.Select(h => new OrderStatusHistoryDto(
            h.FromStatus,
            h.ToStatus,
            h.Note,
            _dateTimeProvider.ConvertToLocal(h.CreatedAtUtc)
        )).ToList();

        string city = string.IsNullOrWhiteSpace(order.DeliveryAddress.City) ? "La Habana" : order.DeliveryAddress.City;
        return new OrderDetailResponse(
            order.Id,
            order.CustomerId,
            order.ClientName,
            order.Phone?.ToDisplayString(),
            order.DeliveryAddress.ToString(),
            new AddressDto(
                city,
                order.DeliveryAddress.Municipality,
                order.DeliveryAddress.Street,
                order.DeliveryAddress.AdditionalInfo
            ),
            items,
            order.Total.Amount,
            order.Total.Currency,
            order.DeliveryZoneName,
            order.DeliveryFee?.Amount,
            order.DeliveryFee?.Currency,
            order.DeliveryFeeOwner,
            order.RestaurantPayment?.Amount ?? order.Total.Amount,
            order.RestaurantPayment?.Currency ?? order.Total.Currency,
            order.Status,
            _dateTimeProvider.ConvertToLocal(order.CreationAtUtc),
            _dateTimeProvider.ConvertToLocal(order.DesiredDeliveryAtUtc),
            order.ReadyAtUtc.HasValue ? _dateTimeProvider.ConvertToLocal(order.ReadyAtUtc.Value) : null,
            order.CanceledAtUtc.HasValue ? _dateTimeProvider.ConvertToLocal(order.CanceledAtUtc.Value) : null,
            order.CancelReason,
            order.InternalNote,
            historyDto
        );
    }
}
