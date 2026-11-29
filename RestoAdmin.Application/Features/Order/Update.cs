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
    DateTime DesiredDeliveryTimeAtLocal,
    List<UpdateOrderItemDto> Items
) : IRequest;

public record UpdateOrderBody(
    string ClientName,
    string Phone,
    AddressDto DeliveryAddress,
    DateTime DesiredDeliveryTimeAtLocal,
    List<UpdateOrderItemDto> Items
);

public record UpdateOrderItemDto(
    Guid ProductId,
    int Quantity
);


public class UpdateOrderCommandValidator : AbstractValidator<UpdateOrderCommand>
{
    private readonly IDateTimeProvider _dateTimeProvider;

    public UpdateOrderCommandValidator(IDateTimeProvider dateTimeProvider)
    {
        _dateTimeProvider = dateTimeProvider;

        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.ClientName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(20);
        // Validación de la hora (ahora viene en local)
        RuleFor(x => x.DesiredDeliveryTimeAtLocal)
            .Must(BeValidDeliveryTime)
            .WithMessage("La hora de entrega debe ser futura y corresponder al día de hoy en Cuba.");
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).NotEmpty();
            item.RuleFor(i => i.Quantity).GreaterThan(0);
        });
        // Validación de dirección
        RuleFor(x => x.DeliveryAddress.City).MaximumLength(100);
        RuleFor(x => x.DeliveryAddress.Municipality).NotEmpty().MaximumLength(100);
        RuleFor(x => x.DeliveryAddress.Street).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DeliveryAddress.AdditionalInfo).MaximumLength(200);
    }

    private bool BeValidDeliveryTime(DateTime localTime)
    {
        var localNow = _dateTimeProvider.LocalNow;
        return localTime > localNow && localTime.Date == localNow.Date;
    }
}

public class UpdateOrderCommandHandler : IRequestHandler<UpdateOrderCommand>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public UpdateOrderCommandHandler(
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task Handle(UpdateOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            throw new NotFoundException(nameof(Order), request.OrderId);

        if (order.Status != OrderStatus.Pendiente)
            throw new DomainException("Solo se pueden editar pedidos en estado Pendiente.");

        // Validación con hora local (ya viene en hora de Cuba, sin convertir)
        var localTime = request.DesiredDeliveryTimeAtLocal;
        var localNow = _dateTimeProvider.LocalNow;

        if (localTime <= localNow)
            throw new DomainException("La hora de entrega debe ser futura.");
        if (localTime.Date != localNow.Date)
            throw new DomainException("La entrega solo puede programarse para hoy.");

        // Actualizar información de contacto y dirección
        var phone = PhoneNumber.Create(request.Phone);
        order.UpdatePhone(phone);
        order.UpdateClientName(request.ClientName);

        string city = string.IsNullOrWhiteSpace(request.DeliveryAddress.City) ? "La Habana" : request.DeliveryAddress.City;
        var address = Address.Create(
            city,
            request.DeliveryAddress.Municipality,
            request.DeliveryAddress.Street,
            request.DeliveryAddress.AdditionalInfo
        );
        order.UpdateDeliveryAddress(address);

        // Convertir la hora local a UTC para almacenar correctamente en base de datos
        var utcDesiredDelivery = _dateTimeProvider.ConvertLocalToUtc(localTime);
        order.UpdateDesiredDeliveryTime(utcDesiredDelivery);

        // Sincronizar ítems (reemplazo inteligente sin borrado total)
        var requestProductIds = request.Items.Select(i => i.ProductId).ToHashSet();
        var existingItemsDict = order.Items.ToDictionary(i => i.ProductId);

        // 1. Eliminar los que ya no vienen en la solicitud
        var itemsToRemove = order.Items.Where(i => !requestProductIds.Contains(i.ProductId)).ToList();
        foreach (var item in itemsToRemove)
        {
            order.RemoveItem(item.ProductId);
        }

        // 2. Procesar los ítems de la solicitud
        foreach (var itemDto in request.Items)
        {
            var product = await _productRepository.GetByIdAsync(itemDto.ProductId, cancellationToken);
            if (product is null)
                throw new NotFoundException(nameof(Product), itemDto.ProductId);
            if (!product.IsActive)
                throw new DomainException($"El producto '{product.Name}' no está disponible.");

            if (existingItemsDict.TryGetValue(itemDto.ProductId, out var existingItem))
            {
                if (existingItem.Quantity != itemDto.Quantity)
                {
                    order.UpdateItemQuantity(itemDto.ProductId, itemDto.Quantity);
                }
            }
            else
            {
                var newItem = new OrderItem(product.Id, product.Name, itemDto.Quantity, product.Price);
                order.AddItem(newItem);
            }
        }

        await _orderRepository.UpdateAsync(order, cancellationToken);
    }
}