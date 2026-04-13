using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Features.DraftOrder;

public record ConfirmDraftOrderCommand(Guid DraftOrderId) : IRequest<Guid>; // Retorna OrderId

public class ConfirmDraftOrderValidator : AbstractValidator<ConfirmDraftOrderCommand>
{
    public ConfirmDraftOrderValidator()
    {
        RuleFor(x => x.DraftOrderId).NotEmpty();
    }
}

public class ConfirmDraftOrderHandler : IRequestHandler<ConfirmDraftOrderCommand, Guid>
{
    private readonly IDraftOrderRepository _draftOrderRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IOrderRepository _orderRepository;

    public ConfirmDraftOrderHandler(
        IDraftOrderRepository draftOrderRepository,
        ICustomerRepository customerRepository,
        IOrderRepository orderRepository)
    {
        _draftOrderRepository = draftOrderRepository;
        _customerRepository = customerRepository;
        _orderRepository = orderRepository;
    }

    public async Task<Guid> Handle(ConfirmDraftOrderCommand request, CancellationToken cancellationToken)
    {
        var draft = await _draftOrderRepository.GetByIdAsync(request.DraftOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.DraftOrder), request.DraftOrderId);

        if (!draft.IsComplete)
            throw new ValidationException("El borrador no está completo. Faltan datos obligatorios.");

        // 1. Resolver cliente por teléfono
        var phoneValue = draft.Phone!.Value;
        var customer = await _customerRepository.GetByPhoneAsync(phoneValue, cancellationToken);

        if (customer == null)
        {
            // Crear nuevo cliente
            customer = new RestoAdmin.Domain.Entities.Customer(draft.ClientName!, draft.Phone!, draft.DeliveryAddress!);
            await _customerRepository.CreateAsync(customer, cancellationToken);
        }
        else
        {
            // Evaluar actualizaciones según banderas
            bool shouldUpdate = false;

            if (draft.UpdateCustomerName && !string.Equals(customer.FullName, draft.ClientName, StringComparison.Ordinal))
            {
                customer.UpdateName(draft.ClientName!);
                shouldUpdate = true;
            }

            if (draft.UpdateCustomerAddress && !customer.DefaultAddress.Equals(draft.DeliveryAddress))
            {
                customer.UpdateContact(draft.Phone!, draft.DeliveryAddress!);
                shouldUpdate = true;
            }

            if (shouldUpdate)
            {
                await _customerRepository.UpdateAsync(customer, cancellationToken);
            }
        }

        // 2. Crear Order
        var order = new RestoAdmin.Domain.Entities.Order(
            customerId: customer.Id,
            clientName: draft.ClientName!,
            phone: draft.Phone!,
            deliveryAddress: draft.DeliveryAddress!,
            desiredDeliveryTimeUtc: draft.DesiredDeliveryTimeUtc!.Value
        );

        foreach (var item in draft.Items)
        {
            var orderItem = new OrderItem(item.ProductId, item.ProductName, item.Quantity, item.UnitPrice);
            order.AddItem(orderItem);
        }

        var orderId = await _orderRepository.CreateAsync(order, cancellationToken);

        // 3. Eliminar borrador
        await _draftOrderRepository.DeleteAsync(draft.Id, cancellationToken);

        return orderId;
    }
}