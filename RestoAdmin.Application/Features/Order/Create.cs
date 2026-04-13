using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.Order;

public record CreateOrderCommand(
    Guid CustomerId,
    string ClientName,
    string Phone,
    string City,
    string Municipality,
    string MainStreet,
    string Street1,
    string? Street2,
    string HouseNumber,
    string? ApartmentNumber,
    string? AdditionalInfo,
    DateTime DesiredDeliveryTimeUtc,
    List<CreateOrderItemDto> Items
) : IRequest<Guid>;

public record CreateOrderItemDto(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPriceAmount,
    string UnitPriceCurrency //Actualmente se va a fijar a CUP
);

public class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.ClientName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(20);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Municipality).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MainStreet).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Street1).NotEmpty().MaximumLength(200);
        RuleFor(x => x.HouseNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.DesiredDeliveryTimeUtc).NotNull().GreaterThan(DateTime.UtcNow);
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).NotEmpty();
            item.RuleFor(i => i.ProductName).NotEmpty().MaximumLength(200);
            item.RuleFor(i => i.Quantity).GreaterThan(0);
            item.RuleFor(i => i.UnitPriceAmount).GreaterThan(0);
            item.RuleFor(i => i.UnitPriceCurrency).NotEmpty().Length(3);
        });
    }
}

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Guid>
{
    private readonly IOrderRepository _orderRepository;
    private readonly ICustomerRepository _customerRepository;

    public CreateOrderCommandHandler(IOrderRepository orderRepository, ICustomerRepository customerRepository)
    {
        _orderRepository = orderRepository;
        _customerRepository = customerRepository;
    }

    public async Task<Guid> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        // Verificar que el cliente existe
        var customer = await _customerRepository.GetByIdAsync(request.CustomerId, cancellationToken);
        if (customer is null)
            throw new ValidationException($"El cliente con ID {request.CustomerId} no existe.");

        // Crear VO de teléfono y dirección
        var phone = PhoneNumber.Create(request.Phone);
        var address = Address.Create(
            request.MainStreet,
            request.City,
            request.Municipality,
            request.Street1,
            request.Street2,
            request.HouseNumber,
            request.ApartmentNumber,
            request.AdditionalInfo
        );

        var order = new Domain.Entities.Order(
            request.CustomerId,
            request.ClientName,
            phone,
            address,
            request.DesiredDeliveryTimeUtc
        );

        foreach (var itemDto in request.Items)
        {
            var unitPrice = Money.Create(itemDto.UnitPriceAmount, itemDto.UnitPriceCurrency);
            var orderItem = new OrderItem(
                itemDto.ProductId,
                itemDto.ProductName,
                itemDto.Quantity,
                unitPrice
            );
            order.AddItem(orderItem);
        }

        return await _orderRepository.CreateAsync(order, cancellationToken);
    }
}