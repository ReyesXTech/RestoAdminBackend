using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Application.Features.Analytics;

/// <summary>
/// Resumen de ventas de los últimos N días. Solo cuentan como venta los pedidos
/// en estado <c>Listo</c>; los pendientes y cancelados se informan aparte para no
/// inflar la caja.
/// </summary>
public record GetAnalyticsSummaryQuery(int Days = 7) : IRequest<AnalyticsSummaryResponse>;

public record CurrencyAmount(string Currency, decimal Amount, int Orders);
public record DeliveryFeeSummary(string Owner, string Currency, decimal Amount, int Orders);
public record TopProductResponse(string ProductName, int Quantity, decimal Amount, string Currency);
public record HourCountResponse(int Hour, int Orders);

public record AnalyticsSummaryResponse(
    int Days,
    int TotalOrders,
    int PendingOrders,
    int ReadyOrders,
    int CancelledOrders,
    List<CurrencyAmount> RevenueByCurrency,
    List<DeliveryFeeSummary> DeliveryFees,
    List<TopProductResponse> TopProducts,
    List<HourCountResponse> PeakHours
);

public class GetAnalyticsSummaryQueryValidator : AbstractValidator<GetAnalyticsSummaryQuery>
{
    public GetAnalyticsSummaryQueryValidator()
    {
        RuleFor(x => x.Days).InclusiveBetween(1, 90);
    }
}

public class GetAnalyticsSummaryQueryHandler : IRequestHandler<GetAnalyticsSummaryQuery, AnalyticsSummaryResponse>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public GetAnalyticsSummaryQueryHandler(IOrderRepository orderRepository, IDateTimeProvider dateTimeProvider)
    {
        _orderRepository = orderRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<AnalyticsSummaryResponse> Handle(GetAnalyticsSummaryQuery request, CancellationToken cancellationToken)
    {
        var toUtc = _dateTimeProvider.UtcNow;
        var fromUtc = toUtc.AddDays(-request.Days);

        var orders = await _orderRepository.GetForPeriodAsync(fromUtc, toUtc, cancellationToken);
        var ready = orders.Where(o => o.Status == OrderStatus.Listo).ToList();

        // Lo que paga el cliente al restaurante puede estar en otra moneda
        // (ej. productos en CUP y pago en USD). El envío se informa aparte.
        var revenue = ready
            .Select(o => new
            {
                o.Id,
                Payment = o.RestaurantPayment ?? o.Total
            })
            .GroupBy(x => x.Payment.Currency.ToString())
            .Select(g => new CurrencyAmount(g.Key, g.Sum(x => x.Payment.Amount), g.Count()))
            .OrderByDescending(x => x.Amount)
            .ToList();

        // Los envíos del mensajero no son venta del restaurante; los del
        // restaurante sí. Se muestran separados para no inflar el revenue.
        var deliveryFees = ready
            .Where(o => o.DeliveryFee is not null && o.DeliveryFeeOwner is not null)
            .GroupBy(o => new
            {
                Owner = o.DeliveryFeeOwner!.Value.ToString(),
                Currency = o.DeliveryFee!.Currency.ToString()
            })
            .Select(g => new DeliveryFeeSummary(
                g.Key.Owner,
                g.Key.Currency,
                g.Sum(o => o.DeliveryFee!.Amount),
                g.Count()))
            .OrderBy(x => x.Owner)
            .ThenByDescending(x => x.Amount)
            .ToList();

        var topProducts = ready
            .SelectMany(o => o.Items.Select(i => new { Item = i }))
            .GroupBy(x => new { x.Item.ProductName, Currency = x.Item.UnitPrice.Currency.ToString() })
            .Select(g => new TopProductResponse(
                g.Key.ProductName,
                g.Sum(x => x.Item.Quantity),
                g.Sum(x => x.Item.CalculateSubtotal().Amount),
                g.Key.Currency))
            .OrderByDescending(p => p.Amount)
            .Take(5)
            .ToList();

        // La hora representativa es la de entrega solicitada, no la de creación:
        // un pedido puede hacerse de madrugada para entregarse al mediodía.
        var peakHours = orders
            .Where(o => o.Status != OrderStatus.Cancelado)
            .GroupBy(o => _dateTimeProvider.ConvertToLocal(o.DesiredDeliveryAtUtc).Hour)
            .Select(g => new HourCountResponse(g.Key, g.Count()))
            .OrderByDescending(h => h.Orders)
            .ThenBy(h => h.Hour)
            .Take(6)
            .ToList();

        return new AnalyticsSummaryResponse(
            request.Days,
            orders.Count,
            orders.Count(o => o.Status == OrderStatus.Pendiente),
            ready.Count,
            orders.Count(o => o.Status == OrderStatus.Cancelado),
            revenue,
            deliveryFees,
            topProducts,
            peakHours
        );
    }
}
