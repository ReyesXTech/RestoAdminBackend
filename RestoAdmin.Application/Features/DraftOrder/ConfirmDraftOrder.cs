using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.DraftOrder;

public record ConfirmDraftOrderCommand(Guid DraftOrderId) : IRequest<Guid>;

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
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<ConfirmDraftOrderHandler> _logger;

    public ConfirmDraftOrderHandler(
        IDraftOrderRepository draftOrderRepository,
        ICustomerRepository customerRepository,
        IOrderRepository orderRepository,
        IDateTimeProvider dateTimeProvider,
        ILogger<ConfirmDraftOrderHandler> logger)
    {
        _draftOrderRepository = draftOrderRepository;
        _customerRepository = customerRepository;
        _orderRepository = orderRepository;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<Guid> Handle(ConfirmDraftOrderCommand request, CancellationToken cancellationToken)
    {
        var draft = await _draftOrderRepository.GetByIdAsync(request.DraftOrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.DraftOrder), request.DraftOrderId);

        if (!draft.IsComplete)
            throw new ValidationException("El borrador no está completo. Faltan datos obligatorios.");

        // Validar hora de entrega
        var desiredUtc = draft.DesiredDeliveryAtUtc!.Value;
        var localTime = _dateTimeProvider.ConvertToLocal(desiredUtc);
        var localNow = _dateTimeProvider.LocalNow;

        if (localTime <= localNow)
            throw new DomainException("La hora de entrega debe ser futura.");
        if (localTime.Date != localNow.Date)
            throw new DomainException("La entrega solo puede programarse para hoy.");

        // 1. Resolver cliente
        var phoneValue = draft.Phone!.Value;
        var customer = await _customerRepository.GetByPhoneAsync(phoneValue, cancellationToken);

        if (customer == null)
        {
            if (string.IsNullOrWhiteSpace(draft.ClientName))
                throw new ValidationException("El nombre del cliente es obligatorio.");

            customer = new Domain.Entities.Customer(draft.ClientName, draft.Phone, draft.DeliveryAddress!);
            await _customerRepository.CreateAsync(customer, cancellationToken);
        }
        else
        {
            bool shouldUpdate = false;
            if (draft.UpdateCustomerName && !string.Equals(customer.FullName, draft.ClientName, StringComparison.Ordinal))
            {
                customer.UpdateName(draft.ClientName!);
                shouldUpdate = true;
            }
            if (draft.UpdateCustomerAddress && !customer.DefaultAddress.Equals(draft.DeliveryAddress))
            {
                customer.UpdateContact(draft.Phone, draft.DeliveryAddress!);
                shouldUpdate = true;
            }
            if (shouldUpdate)
                await _customerRepository.UpdateAsync(customer, cancellationToken);
        }

        // 2. Lógica de creación o actualización
        if (draft.ConfirmedOrderId.HasValue)
        {
            var order = await _orderRepository.GetByIdAsync(draft.ConfirmedOrderId.Value, cancellationToken);

            if (order == null)
            {
                // La orden referenciada ya no existe. Reiniciamos el borrador para crear una nueva.
                _logger.LogWarning("Orden {OrderId} no encontrada para el borrador {DraftId}. Se creará una nueva orden.",
                    draft.ConfirmedOrderId.Value, draft.Id);
                    draft.ResetConfirmation(); 
            }
            else
            {
                if (order.Status != OrderStatus.Pendiente)
                    throw new DomainException("El pedido ya está en preparación y no puede modificarse.");

                if (HasChanges(order, draft))
                {
                    order.UpdateFromDraft(draft);
                    await _orderRepository.UpdateAsync(order, cancellationToken);
                }
                return order.Id;
            }
        }

        // Crear nueva orden (ya sea porque no tenía ConfirmedOrderId o porque se reseteó)
        var newOrder = new Domain.Entities.Order(
            customerId: customer.Id,
            clientName: draft.ClientName!,
            phone: draft.Phone!,
            deliveryAddress: draft.DeliveryAddress!,
            desiredDeliveryTimeUtc: draft.DesiredDeliveryAtUtc!.Value,
            createdAtUtc: _dateTimeProvider.UtcNow
        );

        foreach (var item in draft.Items)
        {
            var orderItem = new OrderItem(item.ProductId, item.ProductName, item.Quantity, item.UnitPrice);
            newOrder.AddItem(orderItem);
        }

        var orderId = await _orderRepository.CreateAsync(newOrder, cancellationToken);
        draft.MarkAsConfirmed(orderId);
        await _draftOrderRepository.UpdateAsync(draft, cancellationToken);
        return orderId;
    }

    private static bool HasChanges(Domain.Entities.Order order, Domain.Entities.DraftOrder draft)
    {
        if (order.ClientName != draft.ClientName) return true;
        if (order.Phone != draft.Phone) return true;
        if (!order.DeliveryAddress.Equals(draft.DeliveryAddress)) return true;
        if (order.DesiredDeliveryAtUtc != draft.DesiredDeliveryAtUtc) return true;

        var orderItems = order.Items.OrderBy(i => i.ProductId).ToList();
        var draftItems = draft.Items.OrderBy(i => i.ProductId).ToList();

        if (orderItems.Count != draftItems.Count) return true;

        for (int i = 0; i < orderItems.Count; i++)
        {
            if (orderItems[i].ProductId != draftItems[i].ProductId) return true;
            if (orderItems[i].Quantity != draftItems[i].Quantity) return true;
            if (orderItems[i].UnitPrice != draftItems[i].UnitPrice) return true;
        }
        return false;
    }
}