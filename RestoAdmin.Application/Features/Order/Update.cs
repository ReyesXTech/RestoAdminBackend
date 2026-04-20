using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.Order;

public record UpdateOrderCommand(
    Guid OrderId,
    string ClientName,
    string Phone,
    AddressDto DeliveryAddress,
    DateTime DesiredDeliveryTimeUtc,
    List<UpdateOrderItemDto> Items
) : IRequest;



public record UpdateOrderItemDto(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPriceAmount,
    Currency UnitPriceCurrency
);

public class UpdateOrderCommandValidator : AbstractValidator<UpdateOrderCommand>
{
    public UpdateOrderCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.ClientName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(20);
        RuleFor(x => x.DesiredDeliveryTimeUtc).GreaterThan(DateTime.UtcNow);
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).NotEmpty();
            item.RuleFor(i => i.ProductName).NotEmpty().MaximumLength(200);
            item.RuleFor(i => i.Quantity).GreaterThan(0);
            item.RuleFor(i => i.UnitPriceAmount).GreaterThan(0);
            // ... otras reglas
            item.RuleFor(i => i.UnitPriceCurrency)
                .IsInEnum()
                .WithMessage("La moneda debe ser CUP, USD o EUR.");
        });
        // Validación de dirección
        RuleFor(x => x.DeliveryAddress.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.DeliveryAddress.Municipality).NotEmpty().MaximumLength(100);
        RuleFor(x => x.DeliveryAddress.MainStreet).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DeliveryAddress.Street1).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DeliveryAddress.HouseNumber).NotEmpty().MaximumLength(50);
    }
}

public class UpdateOrderCommandHandler : IRequestHandler<UpdateOrderCommand>
{
    private readonly IOrderRepository _orderRepository;

    public UpdateOrderCommandHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public async Task Handle(UpdateOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            throw new NotFoundException(nameof(Order), request.OrderId);

        if (order.Status != OrderStatus.Pending)
            throw new DomainException("Solo se pueden editar pedidos en estado Pendiente.");

        // Actualizar información de contacto y dirección
        var phone = PhoneNumber.Create(request.Phone);
        order.UpdatePhone(phone);
        order.UpdateClientName(request.ClientName); 

        var address = Address.Create(
            request.DeliveryAddress.MainStreet,
            request.DeliveryAddress.City,
            request.DeliveryAddress.Municipality,
            request.DeliveryAddress.Street1,
            request.DeliveryAddress.Street2,
            request.DeliveryAddress.HouseNumber,
            request.DeliveryAddress.ApartmentNumber,
            request.DeliveryAddress.AdditionalInfo
        );
        order.UpdateDeliveryAddress(address);

        order.UpdateDesiredDeliveryTime(request.DesiredDeliveryTimeUtc);

        // Sincronizar ítems: eliminamos los que no están en la nueva lista y actualizamos/agregamos
        var currentItemIds = order.Items.Select(i => i.ProductId).ToHashSet();
        var newItemIds = request.Items.Select(i => i.ProductId).ToHashSet();

        // Eliminar ítems que ya no vienen
        foreach (var productId in currentItemIds.Except(newItemIds))
        {
            order.RemoveItem(productId);
        }

        // Agregar o actualizar ítems
        foreach (var itemDto in request.Items)
        {
            var unitPrice = Money.Create(itemDto.UnitPriceAmount, itemDto.UnitPriceCurrency);


            var existingItem = order.Items.FirstOrDefault(i => i.ProductId == itemDto.ProductId);
            if (existingItem != null)
            {
                // Actualizar cantidad (y nombre/precio si se desea, aunque el método actual no lo permite)
                // Asumimos que el nombre y precio no deberían cambiar, pero si lo hacen podríamos forzar eliminación y adición.
                if (existingItem.Quantity != itemDto.Quantity)
                {
                    order.UpdateItemQuantity(itemDto.ProductId, itemDto.Quantity);
                }
                // Si el nombre o precio cambiaron, la forma más segura es eliminar y agregar de nuevo.
                if (existingItem.ProductName != itemDto.ProductName || existingItem.UnitPrice != unitPrice)
                {
                    order.RemoveItem(itemDto.ProductId);
                    var newItem = new OrderItem(itemDto.ProductId, itemDto.ProductName, itemDto.Quantity, unitPrice);
                    order.AddItem(newItem);
                }
            }
            else
            {
                var newItem = new OrderItem(itemDto.ProductId, itemDto.ProductName, itemDto.Quantity, unitPrice);
                order.AddItem(newItem);
            }
        }

        await _orderRepository.UpdateAsync(order, cancellationToken);
    }
}