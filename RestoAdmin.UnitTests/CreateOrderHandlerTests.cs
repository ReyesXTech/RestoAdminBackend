using FluentAssertions;
using Moq;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Application.Features.Order;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.UnitTests;

public class CreateOrderHandlerTests
{
    private readonly Mock<IOrderRepository> _orderRepoMock;
    private readonly Mock<ICustomerRepository> _customerRepoMock;
    private readonly Mock<IProductRepository> _productRepoMock;
    private readonly Mock<IDateTimeProvider> _dateTimeProviderMock;
    private readonly Mock<IOrderStatusHistoryRepository> _historyMock;
    private readonly Mock<ICurrentUserService> _currentUserMock;
    private readonly Mock<ITenantRepository> _tenantRepoMock;
    private readonly Mock<ITenantProvider> _tenantProviderMock;
    private readonly Mock<ICurrentExchangeRateRepository> _exchangeRateMock;
    private readonly CreateOrderCommandHandler _handler;

    // Hora local de Cuba para pruebas (22/04/2026 14:00 local)
    private readonly DateTime _localTime = new DateTime(2026, 4, 22, 14, 0, 0, DateTimeKind.Unspecified);
    // UTC correspondiente (UTC-4) → 18:00
    private readonly DateTime _utcTime = new DateTime(2026, 4, 22, 18, 0, 0, DateTimeKind.Utc);
    private readonly AddressDto _addressDto = new AddressDto("La Habana", "Plaza", "Calle 23 #123", null);
    private readonly PhoneNumber _phone = PhoneNumber.Create("+5351234567");

    public CreateOrderHandlerTests()
    {
        _orderRepoMock = new Mock<IOrderRepository>();
        _customerRepoMock = new Mock<ICustomerRepository>();
        _productRepoMock = new Mock<IProductRepository>();
        _dateTimeProviderMock = new Mock<IDateTimeProvider>();
        _historyMock = new Mock<IOrderStatusHistoryRepository>();
        _historyMock.Setup(x => x.AddAsync(It.IsAny<OrderStatusHistory>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _currentUserMock = new Mock<ICurrentUserService>();
        _tenantRepoMock = new Mock<ITenantRepository>();
        _tenantProviderMock = new Mock<ITenantProvider>();
        _exchangeRateMock = new Mock<ICurrentExchangeRateRepository>();

        _tenantProviderMock.Setup(x => x.TenantId).Returns(Guid.NewGuid());
        _tenantRepoMock
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Tenant("Test", "test-tenant"));

        _handler = new CreateOrderCommandHandler(
            _orderRepoMock.Object,
            _customerRepoMock.Object,
            _productRepoMock.Object,
            _dateTimeProviderMock.Object,
            _historyMock.Object,
            _currentUserMock.Object,
            _tenantRepoMock.Object,
            _tenantProviderMock.Object,
            _exchangeRateMock.Object);
    }

    [Fact]
    public async Task Handle_ValidRequest_CreatesOrder()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var desiredLocalTime = _localTime;

        // Configurar mocks de tiempo
        SetupValidDateTime(desiredLocalTime);

        var defaultAddress = Address.Create("La Habana", "Plaza", "Calle 23 #123");
        var customer = new Customer("Client", _phone, defaultAddress);
        _customerRepoMock.Setup(x => x.GetByPhoneAsync(_phone.Value, default))
            .ReturnsAsync((Customer?)null);   // no existe, se creará
        _customerRepoMock.Setup(x => x.CreateAsync(It.IsAny<Customer>(), default))
            .ReturnsAsync(customerId);

        var product = new Product("Pizza", "Desc", "Detail", Money.Create(10, Currency.CUP), ProductCategory.Pizzas);
        _productRepoMock.Setup(x => x.GetByIdAsync(productId, default))
            .ReturnsAsync(product);

        _orderRepoMock.Setup(x => x.CreateAsync(It.IsAny<Order>(), default))
            .ReturnsAsync(Guid.NewGuid());

        var cmd = new CreateOrderCommand(
            "Client",
            _phone.Value,
            _addressDto,
            desiredLocalTime,
            new List<CreateOrderItemDto> { new(productId, 2) }
        );

        // Act
        var result = await _handler.Handle(cmd, default);

        // Assert
        _orderRepoMock.Verify(x => x.CreateAsync(
            It.Is<Order>(o =>
                o.ClientName == "Client" &&
                o.DesiredDeliveryAtUtc == _utcTime &&
                o.DeliveryAddress.City == "La Habana" &&
                o.DeliveryAddress.Street == "Calle 23 #123"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ProductNotFound_ThrowsNotFoundException()
    {
        var productId = Guid.NewGuid();
        SetupValidDateTime(_localTime);
        _customerRepoMock.Setup(x => x.GetByPhoneAsync(_phone.Value, default))
            .ReturnsAsync((Customer?)null);
        _customerRepoMock.Setup(x => x.CreateAsync(It.IsAny<Customer>(), default))
            .ReturnsAsync(Guid.NewGuid());

        _productRepoMock.Setup(x => x.GetByIdAsync(productId, default))
            .ReturnsAsync((Product?)null);

        var cmd = new CreateOrderCommand(
            "Client",
            _phone.Value,
            _addressDto,
            _localTime,
            new List<CreateOrderItemDto> { new(productId, 1) }
        );

        Func<Task> act = async () => await _handler.Handle(cmd, default);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_InvalidDeliveryTime_ThrowsDomainException()
    {
        var localTime = _localTime;
        // Hora actual local > hora deseada → inválido
        _dateTimeProviderMock.Setup(x => x.ConvertLocalToUtc(localTime)).Returns(_utcTime);
        _dateTimeProviderMock.Setup(x => x.ConvertToLocal(_utcTime)).Returns(localTime);
        _dateTimeProviderMock.Setup(x => x.LocalNow).Returns(localTime.AddHours(1));
        _dateTimeProviderMock.Setup(x => x.UtcNow).Returns(_utcTime);

        _customerRepoMock.Setup(x => x.GetByPhoneAsync(_phone.Value, default))
            .ReturnsAsync((Customer?)null);
        _customerRepoMock.Setup(x => x.CreateAsync(It.IsAny<Customer>(), default))
            .ReturnsAsync(Guid.NewGuid());

        var cmd = new CreateOrderCommand(
            "Client",
            _phone.Value,
            _addressDto,
            localTime,
            new List<CreateOrderItemDto> { new(Guid.NewGuid(), 1) }
        );

        Func<Task> act = async () => await _handler.Handle(cmd, default);
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*La hora de entrega debe ser futura*");
    }

    private void SetupValidDateTime(DateTime localTime)
    {
        _dateTimeProviderMock.Setup(x => x.ConvertLocalToUtc(localTime)).Returns(_utcTime);
        _dateTimeProviderMock.Setup(x => x.ConvertToLocal(_utcTime)).Returns(localTime);
        _dateTimeProviderMock.Setup(x => x.LocalNow).Returns(localTime.AddHours(-1));
        _dateTimeProviderMock.Setup(x => x.UtcNow).Returns(DateTime.UtcNow); // no se usa en validación
    }
}