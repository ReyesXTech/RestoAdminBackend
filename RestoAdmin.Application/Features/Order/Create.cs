using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.Order;

public record CreateOrderCommand(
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
    int Quantity
);

public class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    private readonly IDateTimeProvider _dateTimeProvider;

    public CreateOrderCommandValidator(IDateTimeProvider dateTimeProvider)
    {
        _dateTimeProvider = dateTimeProvider;

        RuleFor(x => x.ClientName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(20);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Municipality).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MainStreet).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Street1)
            .MaximumLength(200);
        RuleFor(x => x.Street2)
            .MaximumLength(200);

        // Al menos una calle no vacía
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.Street1) || !string.IsNullOrWhiteSpace(x.Street2))
            .WithMessage("Debe proporcionar al menos una calle (Calle 1 o Calle 2).");
        RuleFor(x => x.HouseNumber)
            .NotEmpty().MaximumLength(50)
            .Matches(@"\d").WithMessage("El número de casa debe contener al menos un número.");

        RuleFor(x => x.ApartmentNumber)
            .MaximumLength(50)
            .Matches(@"\d").When(x => !string.IsNullOrEmpty(x.ApartmentNumber))
            .WithMessage("El número de apartamento debe contener al menos un número.");
        RuleFor(x => x.DesiredDeliveryTimeUtc)
            .Must(BeValidDeliveryTime)
            .WithMessage("La hora de entrega debe ser futura y corresponder al día de hoy en Cuba.");
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).NotEmpty();
            item.RuleFor(i => i.Quantity).GreaterThan(0);
        });
    }

    private bool BeValidDeliveryTime(DateTime utcTime)
    {
        var localTime = _dateTimeProvider.ConvertToLocal(utcTime);
        var localNow = _dateTimeProvider.LocalNow;
        return localTime > localNow && localTime.Date == localNow.Date;
    }
}

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Guid>
{
    private readonly IOrderRepository _orderRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IProductRepository _productRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CreateOrderCommandHandler(
        IOrderRepository orderRepository,
        ICustomerRepository customerRepository,
        IProductRepository productRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _orderRepository = orderRepository;
        _customerRepository = customerRepository;
        _productRepository = productRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Guid> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        // Validación adicional de hora de entrega
        var localTime = _dateTimeProvider.ConvertToLocal(request.DesiredDeliveryTimeUtc);
        var localNow = _dateTimeProvider.LocalNow;
        if (localTime <= localNow)
            throw new DomainException("La hora de entrega debe ser futura.");
        if (localTime.Date != localNow.Date)
            throw new DomainException("La entrega solo puede programarse para hoy.");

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

        // 1. Verificar cliente
        var customer = await _customerRepository.GetByPhoneAsync(request.Phone, cancellationToken);
    if (customer is null)
    {
        customer = new RestoAdmin.Domain.Entities.Customer(request.ClientName, phone, address);
        await _customerRepository.CreateAsync(customer, cancellationToken);
    }


        // 3. Crear orden
        var order = new Domain.Entities.Order(
            customer.Id,
            request.ClientName,
            phone,
            address,
            request.DesiredDeliveryTimeUtc
        );

        // 4. Procesar ítems
        foreach (var itemDto in request.Items)
        {
            var product = await _productRepository.GetByIdAsync(itemDto.ProductId, cancellationToken);
            if (product is null)
                throw new NotFoundException(nameof(Product), itemDto.ProductId);

            if (!product.IsActive)
                throw new DomainException($"El producto '{product.Name}' no está disponible actualmente.");

            var orderItem = new OrderItem(
                product.Id,
                product.Name,
                itemDto.Quantity,
                product.Price
            );
            order.AddItem(orderItem);
        }

        return await _orderRepository.CreateAsync(order, cancellationToken);
    }
}