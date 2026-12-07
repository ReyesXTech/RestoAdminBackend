using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.Order;

public record CancelOrderCommand(Guid OrderId, string? Reason) : IRequest;
public record CancelOrderBody(string? Reason);

public class CancelOrderCommandValidator : AbstractValidator<CancelOrderCommand>
{
    public CancelOrderCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
    }
}

public class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IOrderStatusHistoryRepository _history;
    private readonly ICurrentUserService _currentUser;

    public CancelOrderCommandHandler(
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

    public async Task Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            throw new NotFoundException(nameof(Order), request.OrderId);

        var fromStatus = order.Status;
        var reason = string.IsNullOrWhiteSpace(request.Reason) ? "Cancelado por el usuario" : request.Reason;

        order.Cancel(reason, _dateTimeProvider.UtcNow);
        await _orderRepository.UpdateAsync(order, cancellationToken);

        await _history.AddAsync(
            new OrderStatusHistory(order.Id, fromStatus, OrderStatus.Cancelado, reason, _currentUser.UserId),
            cancellationToken);
    }
}
