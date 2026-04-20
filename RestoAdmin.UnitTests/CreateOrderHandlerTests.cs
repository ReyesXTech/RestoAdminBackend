using FluentAssertions;
using Moq;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;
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
    private readonly CreateOrderCommandHandler _handler;

    public CreateOrderHandlerTests()
    {
        _orderRepoMock = new Mock<IOrderRepository>();
        _customerRepoMock = new Mock<ICustomerRepository>();
        _productRepoMock = new Mock<IProductRepository>();
        _dateTimeProviderMock = new Mock<IDateTimeProvider>();
        _handler = new CreateOrderCommandHandler(
            _orderRepoMock.Object,
            _customerRepoMock.Object,
            _productRepoMock.Object,
            _dateTimeProviderMock.Object);
    }

    [Fact]
    public async Task Handle_ValidRequest_CreatesOrder()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var desiredTime = DateTime.UtcNow.AddHours(2);

        // Simular que la hora local es futura y del mismo día
        var localTime = desiredTime;
        var localNow = localTime.AddHours(-1);
        _dateTimeProviderMock.Setup(x => x.ConvertToLocal(desiredTime)).Returns(localTime);
        _dateTimeProviderMock.Setup(x => x.LocalNow).Returns(localNow);

        var defaultAddress = Address.Create("Main", "City", "Municipality", "S1", null, "123");
        var customer = new Customer("Client", PhoneNumber.Create("+5351234567"), defaultAddress);
        _customerRepoMock.Setup(x => x.GetByIdAsync(customerId, default))
            .ReturnsAsync(customer);

        var product = new Product("Pizza", "Desc", "Detail", Money.Create(10, Currency.CUP), ProductCategory.Pizza);
        _productRepoMock.Setup(x => x.GetByIdAsync(productId, default))
            .ReturnsAsync(product);

        _orderRepoMock.Setup(x => x.CreateAsync(It.IsAny<Order>(), default))
            .ReturnsAsync(Guid.NewGuid());

        var cmd = new CreateOrderCommand(
            "Client",
            "+5351234567",
            "City",
            "Municipality",
            "Main",
            "S1",
            null,
            "123",
            null,
            null,
            desiredTime,
            new List<CreateOrderItemDto> { new(productId, 2) }
        );

        // Act
        var result = await _handler.Handle(cmd, default);

        // Assert
        _orderRepoMock.Verify(x => x.CreateAsync(It.IsAny<Order>(), default), Times.Once);
    }

    [Fact]
    public async Task Handle_MissingCustomer_ThrowsValidationException()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var desiredTime = DateTime.UtcNow.AddHours(2);

        var localTime = desiredTime;
        var localNow = localTime.AddHours(-1);
        _dateTimeProviderMock.Setup(x => x.ConvertToLocal(desiredTime)).Returns(localTime);
        _dateTimeProviderMock.Setup(x => x.LocalNow).Returns(localNow);

        _customerRepoMock.Setup(x => x.GetByIdAsync(customerId, default))
            .ReturnsAsync((Customer?)null);

        var cmd = new CreateOrderCommand(
            "Client",
            "+5351234567",
            "City",
            "Municipality",
            "Main",
            "S1",
            null,
            "123",
            null,
            null,
            desiredTime,
            new List<CreateOrderItemDto> { new(Guid.NewGuid(), 1) }
        );

        Func<Task> act = async () => await _handler.Handle(cmd, default);
        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
    }

    [Fact]
    public async Task Handle_ProductNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var desiredTime = DateTime.UtcNow.AddHours(2);

        var localTime = desiredTime;
        var localNow = localTime.AddHours(-1);
        _dateTimeProviderMock.Setup(x => x.ConvertToLocal(desiredTime)).Returns(localTime);
        _dateTimeProviderMock.Setup(x => x.LocalNow).Returns(localNow);

        var defaultAddress = Address.Create("Main", "City", "Municipality", "S1", null, "123");
        var customer = new Customer("Client", PhoneNumber.Create("+5351234567"), defaultAddress);
        _customerRepoMock.Setup(x => x.GetByIdAsync(customerId, default))
            .ReturnsAsync(customer);

        _productRepoMock.Setup(x => x.GetByIdAsync(productId, default))
            .ReturnsAsync((Product?)null);

        var cmd = new CreateOrderCommand(
            "Client",
            "+5351234567",
            "City",
            "Municipality",
            "Main",
            "S1",
            null,
            "123",
            null,
            null,
            desiredTime,
            new List<CreateOrderItemDto> { new(productId, 1) }
        );

        Func<Task> act = async () => await _handler.Handle(cmd, default);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_InvalidDeliveryTime_ThrowsDomainException()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var desiredTime = DateTime.UtcNow.AddHours(-1); // Pasado

        var localTime = desiredTime;
        var localNow = localTime.AddHours(1); // Ahora local es posterior → pasado
        _dateTimeProviderMock.Setup(x => x.ConvertToLocal(desiredTime)).Returns(localTime);
        _dateTimeProviderMock.Setup(x => x.LocalNow).Returns(localNow);

        var defaultAddress = Address.Create("Main", "City", "Municipality", "S1", null, "123");
        var customer = new Customer("Client", PhoneNumber.Create("+5351234567"), defaultAddress);
        _customerRepoMock.Setup(x => x.GetByIdAsync(customerId, default))
            .ReturnsAsync(customer);

        var cmd = new CreateOrderCommand(
            "Client",
            "+5351234567",
            "City",
            "Municipality",
            "Main",
            "S1",
            null,
            "123",
            null,
            null,
            desiredTime,
            new List<CreateOrderItemDto> { new(Guid.NewGuid(), 1) }
        );

        Func<Task> act = async () => await _handler.Handle(cmd, default);
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*La hora de entrega debe ser futura*");
    }
}