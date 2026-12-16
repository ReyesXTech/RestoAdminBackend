using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace RestoAdmin.Application.Features.Order;

public record UpdateOrderStatusCommand(Guid OrderId, OrderStatusAction Action) : IRequest;

public enum OrderStatusAction
{
    MarkAsReady
}


public class UpdateOrderStatusCommandValidator : AbstractValidator<UpdateOrderStatusCommand>
{
    public UpdateOrderStatusCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.Action).IsInEnum();
    }
}

public class UpdateOrderStatusCommandHandler : IRequestHandler<UpdateOrderStatusCommand>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IOrderStatusHistoryRepository _history;
    private readonly ICurrentUserService _currentUser;
    private readonly IOrderReadyNotifier _readyNotifier;
    private readonly ITenantRepository _tenants;
    private readonly ITenantProvider _tenantProvider;
    private readonly ILogger<UpdateOrderStatusCommandHandler> _logger;

    public UpdateOrderStatusCommandHandler(
        IOrderRepository orderRepository,
        IDateTimeProvider dateTimeProvider,
        IOrderStatusHistoryRepository history,
        ICurrentUserService currentUser,
        IOrderReadyNotifier readyNotifier,
        ITenantRepository tenants,
        ITenantProvider tenantProvider,
        ILogger<UpdateOrderStatusCommandHandler> logger)
    {
        _orderRepository = orderRepository;
        _dateTimeProvider = dateTimeProvider;
        _history = history;
        _currentUser = currentUser;
        _readyNotifier = readyNotifier;
        _tenants = tenants;
        _tenantProvider = tenantProvider;
        _logger = logger;
    }

    public async Task Handle(UpdateOrderStatusCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            throw new NotFoundException(nameof(Order), request.OrderId);

        var fromStatus = order.Status;

        switch (request.Action)
        {
            case OrderStatusAction.MarkAsReady:
                order.MarkAsReady(_dateTimeProvider.UtcNow);
                break;
            default:
                throw new DomainException("Acción de estado no soportada.");
        }

        await _orderRepository.UpdateAsync(order, cancellationToken);

        if (fromStatus != order.Status)
        {
            await _history.AddAsync(
                new OrderStatusHistory(order.Id, fromStatus, order.Status, "Marcado como listo", _currentUser.UserId),
                cancellationToken);
        }

        // Aviso al cliente: solo en la primera transición a Listo y una sola vez.
        if (fromStatus == OrderStatus.Pendiente &&
            order.Status == OrderStatus.Listo &&
            order.ReadyNotificationSentAtUtc is null)
        {
            var tenantId = _tenantProvider.TenantId;
            if (tenantId is not null)
            {
                var tenant = await _tenants.GetByIdAsync(tenantId.Value, cancellationToken);
                if (tenant is not null)
                {
                    var message = $"Hola {order.ClientName}, tu pedido de {tenant.Name} está listo. Te avisamos por aquí.";
                    var notification = new OrderReadyNotification(
                        order.Id,
                        tenant.Id,
                        tenant.Name,
                        order.ClientName,
                        order.Phone.ToDisplayString(),
                        message);

                    try
                    {
                        await _readyNotifier.NotifyAsync(notification, cancellationToken);
                        order.MarkReadyNotificationSent(_dateTimeProvider.UtcNow);
                        await _orderRepository.UpdateAsync(order, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        // El pedido ya quedó Listo. No deshacemos la operación por
                        // un fallo de WhatsApp; queda registrado para reintento manual.
                        _logger.LogError(ex, "No se pudo avisar al cliente que el pedido {OrderId} está listo.", order.Id);
                    }
                }
            }
        }
    }
}
