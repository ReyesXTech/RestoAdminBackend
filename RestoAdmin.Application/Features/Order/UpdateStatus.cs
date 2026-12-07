using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;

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

    public UpdateOrderStatusCommandHandler(
        IOrderRepository orderRepository,
        IDateTimeProvider dateTimeProvider,
        IOrderStatusHistoryRepository history,
        ICurrentUserService currentUser)
    {
        _orderRepository = orderRepository;
        _dateTimeProvider = dateTimeProvider;
        _history = history;
        _currentUser = currentUser;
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
    }
}
