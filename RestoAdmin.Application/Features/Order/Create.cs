using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;
using System.Text.Json;

namespace RestoAdmin.Application.Features.Order;

public record CreateOrderCommand(
    string ClientName,
    string Phone,
    AddressDto DeliveryAddress,
    DateTime DesiredDeliveryTimeAtLocal,
    List<CreateOrderItemDto> Items,
    string? DeliveryZoneName = null,
    DeliveryFeeOwner? DeliveryFeeOwnerOverride = null,
    Currency? RestaurantPaymentCurrency = null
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
        RuleFor(x => x.DeliveryAddress.City).MaximumLength(100);
        RuleFor(x => x.DeliveryAddress.Municipality).NotEmpty().MaximumLength(100);
        RuleFor(x => x.DeliveryAddress.Street).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DeliveryAddress.AdditionalInfo).MaximumLength(500);
        RuleFor(x => x.DesiredDeliveryTimeAtLocal)
            .Must(BeValidDeliveryTime)
            .WithMessage("La hora de entrega debe ser futura y corresponder al día de hoy en Cuba.");

        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).NotEmpty();
            item.RuleFor(i => i.Quantity).GreaterThan(0);
        });

        RuleFor(x => x.DeliveryZoneName).MaximumLength(120);
        RuleFor(x => x.DeliveryFeeOwnerOverride)
            .IsInEnum()
            .When(x => x.DeliveryFeeOwnerOverride.HasValue);
        RuleFor(x => x.RestaurantPaymentCurrency)
            .IsInEnum()
            .When(x => x.RestaurantPaymentCurrency.HasValue);
    }

    private bool BeValidDeliveryTime(DateTime localTime)
    {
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
    private readonly IOrderStatusHistoryRepository _history;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantRepository _tenants;
    private readonly ITenantProvider _tenantProvider;
    private readonly ICurrentExchangeRateRepository _exchangeRates;

    public CreateOrderCommandHandler(
        IOrderRepository orderRepository,
        ICustomerRepository customerRepository,
        IProductRepository productRepository,
        IDateTimeProvider dateTimeProvider,
        IOrderStatusHistoryRepository history,
        ICurrentUserService currentUser,
        ITenantRepository tenants,
        ITenantProvider tenantProvider,
        ICurrentExchangeRateRepository exchangeRates)
    {
        _orderRepository = orderRepository;
        _customerRepository = customerRepository;
        _productRepository = productRepository;
        _dateTimeProvider = dateTimeProvider;
        _history = history;
        _currentUser = currentUser;
        _tenants = tenants;
        _tenantProvider = tenantProvider;
        _exchangeRates = exchangeRates;
    }

    public async Task<Guid> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        // 1. Convertir la fecha recibida (que representa hora local de Cuba) a UTC
        var utcDesiredDelivery = _dateTimeProvider.ConvertLocalToUtc(request.DesiredDeliveryTimeAtLocal);
        var utcNow = _dateTimeProvider.UtcNow;

        // 2. Validar usando la hora local (opcional, puedes validar con UTC directamente)
        var localDesired = _dateTimeProvider.ConvertToLocal(utcDesiredDelivery);
        var localNow = _dateTimeProvider.LocalNow;
        if (localDesired <= localNow)
            throw new DomainException("La hora de entrega debe ser futura.");
        if (localDesired.Date != localNow.Date)
            throw new DomainException("La entrega solo puede programarse para hoy.");

        var phone = PhoneNumber.Create(request.Phone);

        string city = string.IsNullOrWhiteSpace(request.DeliveryAddress.City) ? "La Habana" : request.DeliveryAddress.City;

        var address = Address.Create(
            city,
            request.DeliveryAddress.Municipality,
            request.DeliveryAddress.Street,
            request.DeliveryAddress.AdditionalInfo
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
            utcDesiredDelivery,
            utcNow 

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

        // 5. Resolver envío y forma de pago del restaurante
        var tenantId = _tenantProvider.TenantId
            ?? throw new DomainException("No hay restaurante resuelto.");
        var tenant = await _tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new DomainException("El restaurante no existe.");

        decimal? zoneFee = null;
        Currency zoneCurrency = Currency.CUP;
        DeliveryFeeOwner? zoneOwner = null;

        if (!string.IsNullOrWhiteSpace(request.DeliveryZoneName))
        {
            if (string.IsNullOrWhiteSpace(tenant.DeliveryZones))
                throw new DomainException("La zona de entrega indicada no existe.");

            using var zonesDoc = JsonDocument.Parse(tenant.DeliveryZones);
            JsonElement? found = null;
            foreach (var zone in zonesDoc.RootElement.EnumerateArray())
            {
                if (zone.TryGetProperty("place", out var place) &&
                    place.ValueKind == JsonValueKind.String &&
                    string.Equals(place.GetString(), request.DeliveryZoneName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    found = zone;
                    break;
                }
            }

            if (found is null)
                throw new DomainException($"La zona de entrega '{request.DeliveryZoneName}' no existe.");

            if (!found.Value.TryGetProperty("fee", out var feeElement) || !feeElement.TryGetDecimal(out var feeValue))
                throw new DomainException("La zona de entrega no tiene un costo de envío válido.");

            zoneFee = feeValue;

            if (found.Value.TryGetProperty("feeCurrency", out var currencyElement) &&
                currencyElement.ValueKind == JsonValueKind.String &&
                Enum.TryParse<Currency>(currencyElement.GetString(), true, out var parsedCurrency))
                zoneCurrency = parsedCurrency;

            if (found.Value.TryGetProperty("feeOwner", out var ownerElement) &&
                ownerElement.ValueKind == JsonValueKind.String &&
                Enum.TryParse<DeliveryFeeOwner>(ownerElement.GetString(), true, out var parsedOwner))
                zoneOwner = parsedOwner;
        }

        DeliveryFeeOwner? feeOwner = tenant.DeliveryFeeMode switch
        {
            DeliveryFeeMode.Restaurant => DeliveryFeeOwner.Restaurant,
            DeliveryFeeMode.Messenger => DeliveryFeeOwner.Messenger,
            DeliveryFeeMode.Custom => request.DeliveryFeeOwnerOverride ?? zoneOwner ?? DeliveryFeeOwner.Messenger,
            _ => DeliveryFeeOwner.Messenger
        };

        var deliveryFee = zoneFee.HasValue ? Money.Create(zoneFee.Value, zoneCurrency) : null;
        if (deliveryFee is null) feeOwner = null;

        order.SetDeliveryDetails(request.DeliveryZoneName, deliveryFee, feeOwner);

        var paymentCurrency = request.RestaurantPaymentCurrency ?? Currency.CUP;
        Money restaurantPayment;
        if (paymentCurrency == Currency.CUP)
        {
            restaurantPayment = Money.Create(order.Total.Amount, Currency.CUP);
        }
        else
        {
            var currentRate = await _exchangeRates.GetCurrentAsync(cancellationToken)
                ?? throw new DomainException("No hay una tasa de cambio configurada para cobrar en esa moneda.");

            var rate = paymentCurrency switch
            {
                Currency.USD => currentRate.Rates.UsdToCup,
                Currency.EUR => currentRate.Rates.EurToCup,
                _ => throw new DomainException("Moneda de pago no soportada.")
            };

            if (rate <= 0)
                throw new DomainException("La tasa de cambio configurada no es válida.");

            restaurantPayment = Money.Create(order.Total.Amount / rate, paymentCurrency);
        }

        order.SetRestaurantPayment(restaurantPayment);

        var orderId = await _orderRepository.CreateAsync(order, cancellationToken);

        await _history.AddAsync(
            new OrderStatusHistory(
                order.Id,
                OrderStatus.Pendiente,
                OrderStatus.Pendiente,
                "Pedido creado",
                _currentUser.UserId),
            cancellationToken);

        return orderId;
    }
}