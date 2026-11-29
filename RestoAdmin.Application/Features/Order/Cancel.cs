using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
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

    public CancelOrderCommandHandler(IOrderRepository orderRepository, IDateTimeProvider dateTimeProvider)
    {
        _orderRepository = orderRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            throw new NotFoundException(nameof(Order), request.OrderId);

        // Usar razón por defecto si no se proporciona
        var reason = string.IsNullOrWhiteSpace(request.Reason) ? "Cancelado por el usuario" : request.Reason;

        order.Cancel(reason, _dateTimeProvider.UtcNow);
        await _orderRepository.UpdateAsync(order, cancellationToken);
    }
}