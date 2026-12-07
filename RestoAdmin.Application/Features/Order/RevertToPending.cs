using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.Order;

public record RevertOrderToPendingCommand(Guid OrderId) : IRequest;

public class RevertOrderToPendingCommandValidator : AbstractValidator<RevertOrderToPendingCommand>
{
    public RevertOrderToPendingCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
    }
}

public class RevertOrderToPendingCommandHandler : IRequestHandler<RevertOrderToPendingCommand>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IOrderStatusHistoryRepository _history;
    private readonly ICurrentUserService _currentUser;

    public RevertOrderToPendingCommandHandler(
        IOrderRepository orderRepository,
        IOrderStatusHistoryRepository history,
        ICurrentUserService currentUser)
    {
        _orderRepository = orderRepository;
        _history = history;
        _currentUser = currentUser;
    }

    public async Task Handle(RevertOrderToPendingCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            throw new NotFoundException(nameof(Order), request.OrderId);

        var fromStatus = order.Status;
        order.RevertToPending();
        await _orderRepository.UpdateAsync(order, cancellationToken);

        await _history.AddAsync(
            new OrderStatusHistory(order.Id, fromStatus, OrderStatus.Pendiente, "Revertido a pendiente", _currentUser.UserId),
            cancellationToken);
    }
}
