using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Application.Features.Order;

public record GetOrderByIdQuery(Guid Id) : IRequest<OrderDetailResponse>;

public record OrderDetailResponse(
    Guid Id,
    Guid CustomerId,
    string ClientName,
    string Phone,
    string DeliveryAddress,          // Formateada, sin campos separados
    List<OrderItemDto> Items,
    decimal TotalAmount,
    string TotalCurrency,
    OrderStatus Status,
    DateTime OrderTimeUtc,
    DateTime DesiredDeliveryTimeUtc,
    DateTime? ReadyTimeUtc,
    DateTime? CanceledTimeUtc
);

public record OrderItemDto(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPriceAmount,
    string UnitPriceCurrency,
    decimal SubtotalAmount,
    string SubtotalCurrency
);

public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDetailResponse>
{
    private readonly IOrderRepository _orderRepository;

    public GetOrderByIdQueryHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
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

        return new OrderDetailResponse(
            order.Id,
            order.CustomerId,
            order.ClientName,
            order.Phone.Value,
            order.DeliveryAddress.ToString(),
            items,
            order.Total.Amount,
            order.Total.Currency,
            order.Status,
            order.OrderTimeUtc,
            order.DesiredDeliveryTimeUtc,
            order.ReadyTimeUtc,
            order.CanceledTimeUtc
        );
    }
}