using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;

namespace RestoAdmin.Application.Features.Order;

/// <summary>
/// Nota interna del equipo sobre un pedido. No la ve el cliente.
/// </summary>
public record UpdateOrderNoteCommand(Guid OrderId, string? Note) : IRequest;

public class UpdateOrderNoteCommandValidator : AbstractValidator<UpdateOrderNoteCommand>
{
    public UpdateOrderNoteCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.Note).MaximumLength(500);
    }
}

public class UpdateOrderNoteCommandHandler : IRequestHandler<UpdateOrderNoteCommand>
{
    private readonly IOrderRepository _orderRepository;

    public UpdateOrderNoteCommandHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task Handle(UpdateOrderNoteCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            throw new NotFoundException(nameof(Order), request.OrderId);

        order.SetInternalNote(request.Note);
        await _orderRepository.UpdateAsync(order, cancellationToken);
    }
}
