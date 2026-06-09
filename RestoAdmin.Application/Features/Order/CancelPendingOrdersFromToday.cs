using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace RestoAdmin.Application.Features.Order;

public record CancelPendingOrdersFromTodayCommand : IRequest;

public class CancelPendingOrdersFromTodayValidator : AbstractValidator<CancelPendingOrdersFromTodayCommand>
{
    public CancelPendingOrdersFromTodayValidator()
    {
        // No hay campos que validar, es un comando vacío.
    }
}
public class CancelPendingOrdersFromTodayHandler : IRequestHandler<CancelPendingOrdersFromTodayCommand>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<CancelPendingOrdersFromTodayHandler> _logger;

    public CancelPendingOrdersFromTodayHandler(
        IOrderRepository orderRepository,
        IDateTimeProvider dateTimeProvider,
        ILogger<CancelPendingOrdersFromTodayHandler> logger)
    {
        _orderRepository = orderRepository;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task Handle(CancelPendingOrdersFromTodayCommand request, CancellationToken cancellationToken)
    {
        var todayLocal = _dateTimeProvider.LocalNow.Date;
        var startUtc = _dateTimeProvider.ConvertLocalToUtc(todayLocal);
        var endUtc = startUtc.AddDays(1);

        var pendingOrders = await _orderRepository.GetOrdersForDateRangeAndStatus(
            startUtc, endUtc, OrderStatus.Pendiente, cancellationToken);

        const string motivo = "Cancelado automáticamente al final del día";

        foreach (var order in pendingOrders)
        {
            order.Cancel(motivo, _dateTimeProvider.UtcNow);
            await _orderRepository.UpdateAsync(order, cancellationToken);
        }

        _logger.LogInformation("Cancelados {Count} pedidos pendientes del día {Date}",
            pendingOrders.Count, todayLocal.ToShortDateString());
    }
}