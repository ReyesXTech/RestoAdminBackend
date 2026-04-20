using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Application.Features.DraftOrder;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;
using Xunit;

namespace RestoAdmin.UnitTests;

public class ConfirmDraftOrderHandlerTests
{
    private readonly Mock<IDraftOrderRepository> _draftRepoMock;
    private readonly Mock<ICustomerRepository> _customerRepoMock;
    private readonly Mock<IOrderRepository> _orderRepoMock;
    private readonly Mock<IDateTimeProvider> _dateTimeProviderMock;
    private readonly Mock<ILogger<ConfirmDraftOrderHandler>> _loggerMock;
    private readonly ConfirmDraftOrderHandler _handler;
    private readonly PhoneNumber _phone = PhoneNumber.Create("+5351234567");
    private readonly Address _address = Address.Create("Main", "City", "Municipality", "S1", null, "123");

    public ConfirmDraftOrderHandlerTests()
    {
        _draftRepoMock = new Mock<IDraftOrderRepository>();
        _customerRepoMock = new Mock<ICustomerRepository>();
        _orderRepoMock = new Mock<IOrderRepository>();
        _dateTimeProviderMock = new Mock<IDateTimeProvider>();
        _loggerMock = new Mock<ILogger<ConfirmDraftOrderHandler>>();
        _handler = new ConfirmDraftOrderHandler(
            _draftRepoMock.Object,
            _customerRepoMock.Object,
            _orderRepoMock.Object,
            _dateTimeProviderMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_NewDraft_CreatesOrderAndCustomer()
    {
        // Arrange
        var draft = CreateCompleteDraft();
        var desiredTime = draft.DesiredDeliveryTimeUtc!.Value;
        SetupDateTimeProvider(desiredTime);
        _draftRepoMock.Setup(x => x.GetByIdAsync(draft.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(draft);
        _customerRepoMock.Setup(x => x.GetByPhoneAsync(_phone.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Customer?)null);
        _customerRepoMock.Setup(x => x.CreateAsync(It.IsAny<Customer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());
        _orderRepoMock.Setup(x => x.CreateAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());

        // Act
        var result = await _handler.Handle(new ConfirmDraftOrderCommand(draft.Id), CancellationToken.None);

        // Assert
        _orderRepoMock.Verify(x => x.CreateAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()), Times.Once);
        _draftRepoMock.Verify(x => x.UpdateAsync(It.Is<DraftOrder>(d => d.ConfirmedOrderId.HasValue), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ExistingCustomer_UpdatesIfRequested()
    {
        // Arrange
        var draft = CreateCompleteDraft();
        draft.SetUpdatePreferences(true, true);
        draft.SetClientName("Updated Name");
        draft.SetDeliveryAddress(Address.Create("New Main", "New City", "New Muni", "S1", null, "456"));

        SetupDateTimeProvider(draft.DesiredDeliveryTimeUtc!.Value);
        _draftRepoMock.Setup(x => x.GetByIdAsync(draft.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(draft);

        var existingCustomer = new Customer("Old Name", _phone, _address);
        _customerRepoMock.Setup(x => x.GetByPhoneAsync(_phone.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingCustomer);
        _orderRepoMock.Setup(x => x.CreateAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());

        // Act
        await _handler.Handle(new ConfirmDraftOrderCommand(draft.Id), CancellationToken.None);

        // Assert
        Assert.Equal("Updated Name", existingCustomer.FullName);
        Assert.Equal("New Main", existingCustomer.DefaultAddress.MainStreet);
        _customerRepoMock.Verify(x => x.UpdateAsync(existingCustomer, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ConfirmedOrderExists_UpdatesOrder()
    {
        // Arrange
        var draft = CreateCompleteDraft();
        var orderId = Guid.NewGuid();
        draft.MarkAsConfirmed(orderId);
        var desiredTime = draft.DesiredDeliveryTimeUtc!.Value;
        SetupDateTimeProvider(desiredTime);

        _draftRepoMock.Setup(x => x.GetByIdAsync(draft.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(draft);
        _customerRepoMock.Setup(x => x.GetByPhoneAsync(_phone.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Customer("Client", _phone, _address));

        var existingOrder = new Order(Guid.NewGuid(), "Old Client", _phone, _address, desiredTime);
        existingOrder.AddItem(new OrderItem(Guid.NewGuid(), "Old Product", 1, Money.Create(5, Currency.CUP)));
        _orderRepoMock.Setup(x => x.GetByIdAsync(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingOrder);

        // Act
        await _handler.Handle(new ConfirmDraftOrderCommand(draft.Id), CancellationToken.None);

        // Assert
        _orderRepoMock.Verify(x => x.UpdateAsync(It.Is<Order>(o => o.ClientName == "Client"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ConfirmedOrderNotFound_ResetsAndCreatesNew()
    {
        // Arrange
        var draft = CreateCompleteDraft();
        var oldOrderId = Guid.NewGuid();
        draft.MarkAsConfirmed(oldOrderId);
        SetupDateTimeProvider(draft.DesiredDeliveryTimeUtc!.Value);

        _draftRepoMock.Setup(x => x.GetByIdAsync(draft.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(draft);
        _customerRepoMock.Setup(x => x.GetByPhoneAsync(_phone.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Customer("Client", _phone, _address));
        _orderRepoMock.Setup(x => x.GetByIdAsync(oldOrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Order?)null);

        var newOrderId = Guid.NewGuid();
        _orderRepoMock.Setup(x => x.CreateAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(newOrderId);

        // Act
        var result = await _handler.Handle(new ConfirmDraftOrderCommand(draft.Id), CancellationToken.None);

        // Assert
        // Verificar que se registró el warning
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("no encontrada")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);

        // Verificar que se creó una nueva orden
        _orderRepoMock.Verify(x => x.CreateAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()), Times.Once);

        // Verificar que el draft ahora tiene el nuevo OrderId
        Assert.Equal(newOrderId, draft.ConfirmedOrderId);
        Assert.Equal(newOrderId, result);
    }

    [Fact]
    public async Task Handle_OrderNotPending_ThrowsDomainException()
    {
        // Arrange
        var draft = CreateCompleteDraft();
        var orderId = Guid.NewGuid();
        draft.MarkAsConfirmed(orderId);
        SetupDateTimeProvider(draft.DesiredDeliveryTimeUtc!.Value);

        _draftRepoMock.Setup(x => x.GetByIdAsync(draft.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(draft);
        _customerRepoMock.Setup(x => x.GetByPhoneAsync(_phone.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Customer("Client", _phone, _address));

        var existingOrder = new Order(Guid.NewGuid(), "Client", _phone, _address, draft.DesiredDeliveryTimeUtc.Value);
        existingOrder.MarkAsReady();
        _orderRepoMock.Setup(x => x.GetByIdAsync(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingOrder);

        // Act
        Func<Task> act = async () => await _handler.Handle(new ConfirmDraftOrderCommand(draft.Id), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*preparación*");
    }

    [Fact]
    public async Task Handle_InvalidDeliveryTime_ThrowsDomainException()
    {
        // Arrange
        var draft = CreateCompleteDraft();
        draft.SetDesiredDeliveryTime(DateTime.UtcNow.AddHours(-1)); // Pasado
        SetupDateTimeProvider(draft.DesiredDeliveryTimeUtc!.Value, isValid: false);

        _draftRepoMock.Setup(x => x.GetByIdAsync(draft.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(draft);

        // Act
        Func<Task> act = async () => await _handler.Handle(new ConfirmDraftOrderCommand(draft.Id), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*futura*");
    }

    private DraftOrder CreateCompleteDraft()
    {
        var draft = DraftOrder.CreateWithPhone(_phone);
        draft.SetClientName("Client");
        draft.SetDeliveryAddress(_address);
        draft.SetDesiredDeliveryTime(DateTime.UtcNow.AddHours(2));
        draft.AddItem(Guid.NewGuid(), "Product", 1, Money.Create(10, Currency.CUP));
        return draft;
    }

    private void SetupDateTimeProvider(DateTime utcTime, bool isValid = true)
    {
        var localTime = TimeZoneInfo.ConvertTimeFromUtc(
            utcTime,
            TimeZoneInfo.FindSystemTimeZoneById("America/Havana"));
        var localNow = isValid
            ? localTime.AddHours(-1) // Simular que es futuro
            : localTime.AddHours(1); // Simular que es pasado

        _dateTimeProviderMock.Setup(x => x.ConvertToLocal(utcTime)).Returns(localTime);
        _dateTimeProviderMock.Setup(x => x.LocalNow).Returns(localNow);
    }
}