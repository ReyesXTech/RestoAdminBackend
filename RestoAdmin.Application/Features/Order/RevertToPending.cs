using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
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

    public RevertOrderToPendingCommandHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task Handle(RevertOrderToPendingCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            throw new NotFoundException(nameof(Order), request.OrderId);

        order.RevertToPending();
        await _orderRepository.UpdateAsync(order, cancellationToken);
    }
}