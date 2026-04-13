using Xunit;
using Moq;
using RestoAdmin.Application.Features.Order;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.ValueObjects;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using FluentAssertions;

namespace RestoAdmin.UnitTests;

public class CreateOrderHandlerTests
{
    [Fact]
    public async Task Handle_ValidRequest_CreatesOrder()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var customerRepo = new Mock<ICustomerRepository>();

        var customerId = Guid.NewGuid();
        var defaultAddress = Address.Create("Main", "City", "Municipality", "S1", null, "123");
        customerRepo.Setup(x => x.GetByIdAsync(customerId, default)).ReturnsAsync(new Customer("Client", PhoneNumber.Create("+12345678901"), defaultAddress));

        orderRepo.Setup(x => x.CreateAsync(It.IsAny<Order>(), default)).ReturnsAsync(Guid.NewGuid());

        var handler = new CreateOrderCommandHandler(orderRepo.Object, customerRepo.Object);

        var cmd = new CreateOrderCommand(
            customerId,
            "Client",
            "+12345678901",
            "City",
            "Municipality",
            "Main",
            "S1",
            null,
            "123",
            null,
            null,
            DateTime.UtcNow.AddHours(2),
            new List<CreateOrderItemDto> { new CreateOrderItemDto(Guid.NewGuid(), "Prod", 1, 10m, "CUP") }
        );

        var result = await handler.Handle(cmd, default);

        orderRepo.Verify(x => x.CreateAsync(It.IsAny<Order>(), default), Times.Once);
    }

    [Fact]
    public async Task Handle_MissingCustomer_ThrowsValidationException()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var customerRepo = new Mock<ICustomerRepository>();

        var customerId = Guid.NewGuid();
        customerRepo.Setup(x => x.GetByIdAsync(customerId, default)).ReturnsAsync((Customer?)null);

        var handler = new CreateOrderCommandHandler(orderRepo.Object, customerRepo.Object);

        var cmd = new CreateOrderCommand(
            customerId,
            "Client",
            "+12345678901",
            "City",
            "Municipality",
            "Main",
            "S1",
            null,
            "123",
            null,
            null,
            DateTime.UtcNow.AddHours(2),
            new List<CreateOrderItemDto> { new CreateOrderItemDto(Guid.NewGuid(), "Prod", 1, 10m, "CUP") }
        );

        Func<Task> act = async () => await handler.Handle(cmd, default);
        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
    }
}
