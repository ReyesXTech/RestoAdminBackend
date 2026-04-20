using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;
using System;
using Xunit;

namespace RestoAdmin.UnitTests;

public class OrderTests
{
    private readonly Guid _customerId = Guid.NewGuid();
    private readonly Address _address = Address.Create("Main", "City", "Municipality", "S1", null, "123");
    private readonly PhoneNumber _phone = PhoneNumber.Create("+5351234567");

    [Fact]
    public void CreateOrder_Valid_SetsProperties()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        Assert.Equal(_customerId, order.CustomerId);
        Assert.Equal("Client", order.ClientName);
        Assert.Equal(OrderStatus.Pending, order.Status);
    }

    [Fact]
    public void AddItem_RecalculateTotal()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        var item = new OrderItem(Guid.NewGuid(), "P", 2, Money.Create(5, Currency.CUP));
        order.AddItem(item);
        Assert.Single(order.Items);
        Assert.Equal(10m, order.Total.Amount);
    }

    [Fact]
    public void AddItem_WhenNotPending_Throws()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        order.MarkAsReady();
        Assert.Throws<DomainException>(() => order.AddItem(new OrderItem(Guid.NewGuid(), "P", 1, Money.Create(1))));
    }

    [Fact]
    public void UpdateItemQuantity_Works()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        var productId = Guid.NewGuid();
        var item = new OrderItem(productId, "P", 2, Money.Create(5, Currency.CUP));
        order.AddItem(item);

        order.UpdateItemQuantity(productId, 5);
        Assert.Equal(5, order.Items.First().Quantity);
        Assert.Equal(25m, order.Total.Amount);
    }

    [Fact]
    public void Cancel_Order_SetsStatusCancelledAndReason()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        order.Cancel("Cliente pidió cancelar");
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal("Cliente pidió cancelar", order.CancelReason);
        Assert.NotNull(order.CanceledTimeUtc);
    }

    [Fact]
    public void Cancel_WithoutReason_UsesDefault()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        order.Cancel();
        Assert.Equal("Cancelado por el usuario", order.CancelReason);
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_Throws()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        order.Cancel();
        Assert.Throws<DomainException>(() => order.Cancel());
    }

    [Fact]
    public void Cancel_WhenReady_Throws()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        order.MarkAsReady();
        Assert.Throws<DomainException>(() => order.Cancel());
    }

    [Fact]
    public void MarkAsReady_FromPending_ChangesStatus()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        order.MarkAsReady();
        Assert.Equal(OrderStatus.Ready, order.Status);
        Assert.NotNull(order.ReadyTimeUtc);
    }

    [Fact]
    public void MarkAsReady_WhenAlreadyReady_DoesNothing()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        order.MarkAsReady();
        var readyTime = order.ReadyTimeUtc;
        order.MarkAsReady(); // No debe lanzar excepción ni cambiar estado
        Assert.Equal(OrderStatus.Ready, order.Status);
        Assert.Equal(readyTime, order.ReadyTimeUtc);
    }

    [Fact]
    public void MarkAsReady_WhenCancelled_Throws()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        order.Cancel();
        Assert.Throws<DomainException>(() => order.MarkAsReady());
    }

    [Fact]
    public void RevertToPending_FromReady_Works()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        order.MarkAsReady();
        order.RevertToPending();
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.ReadyTimeUtc);
    }

    [Fact]
    public void RevertToPending_FromCancelled_Works()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        order.Cancel();
        order.RevertToPending();
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.CanceledTimeUtc);
        Assert.Null(order.CancelReason);
    }

    [Fact]
    public void RevertToPending_WhenAlreadyPending_Throws()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        Assert.Throws<DomainException>(() => order.RevertToPending());
    }

    [Fact]
    public void UpdateFromDraft_UpdatesAllFields()
    {
        // Arrange
        var order = new Order(_customerId, "Old Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        var oldProductId = Guid.NewGuid();
        order.AddItem(new OrderItem(oldProductId, "Old Product", 1, Money.Create(5, Currency.CUP)));

        // Crear un draft válido pero VACÍO (sin ítems)
        var draft = DraftOrder.CreateWithPhone(_phone);
        draft.SetClientName("New Client");
        draft.SetDeliveryAddress(Address.Create("New Main", "New City", "New Muni", "S1", null, "456"));
        draft.SetDesiredDeliveryTime(DateTime.UtcNow.AddHours(3));
        var newProductId = Guid.NewGuid();
        draft.AddItem(newProductId, "New Product", 3, Money.Create(10, Currency.CUP));

        // Act
        order.UpdateFromDraft(draft);

        // Assert
        Assert.Equal("New Client", order.ClientName);
        Assert.Equal("New Main", order.DeliveryAddress.MainStreet);
        Assert.Single(order.Items); // Solo debe quedar el ítem del draft
        var item = order.Items.First();
        Assert.Equal(newProductId, item.ProductId);
        Assert.Equal("New Product", item.ProductName);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(30m, order.Total.Amount);
    }

    [Fact]
    public void UpdateFromDraft_WhenNotPending_Throws()
    {
        var order = new Order(_customerId, "Client", _phone, _address, DateTime.UtcNow.AddHours(1));
        order.MarkAsReady();
        var draft = CreateValidDraft();
        Assert.Throws<DomainException>(() => order.UpdateFromDraft(draft));
    }

    private DraftOrder CreateValidDraft()
    {
        var draft = DraftOrder.CreateWithPhone(_phone);
        draft.SetClientName("Client");
        draft.SetDeliveryAddress(_address);
        draft.SetDesiredDeliveryTime(DateTime.UtcNow.AddHours(2));
        draft.AddItem(Guid.NewGuid(), "Product", 1, Money.Create(10, Currency.CUP));
        return draft;
    }
}