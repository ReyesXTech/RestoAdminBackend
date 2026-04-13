using System;
using Xunit;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.UnitTests;

public class OrderTests
{
    [Fact]
    public void CreateOrder_Valid_SetsProperties()
    {
        var cid = Guid.NewGuid();
        var a = Address.Create("Main","City","Municipality","S1",null,"123");
        var phone = PhoneNumber.Create("+12345678901");
        var order = new Order(cid, "Client", phone, a, DateTime.UtcNow.AddHours(1));

        Assert.Equal(cid, order.CustomerId);
        Assert.Equal("Client", order.ClientName);
        Assert.Equal(RestoAdmin.Domain.Enums.OrderStatus.Pending, order.Status);
    }

    [Fact]
    public void AddItem_RecalculateTotal()
    {
        var cid = Guid.NewGuid();
        var a = Address.Create("Main","City","Municipality","S1",null,"123");
        var phone = PhoneNumber.Create("+12345678901");
        var order = new Order(cid, "Client", phone, a, DateTime.UtcNow.AddHours(1));

        var item = new OrderItem(Guid.NewGuid(), "P", 2, Money.Create(5, "CUP"));
        order.AddItem(item);

        Assert.Single(order.Items);
        Assert.Equal(10m, order.Total.Amount);
    }

    [Fact]
    public void AddItem_WhenNotPending_Throws()
    {
        var cid = Guid.NewGuid();
        var a = Address.Create("Main","City","Municipality","S1",null,"123");
        var phone = PhoneNumber.Create("+12345678901");
        var order = new Order(cid, "Client", phone, a, DateTime.UtcNow.AddHours(1));

        order.MarkAsReady();
        Assert.Throws<DomainException>(() => order.AddItem(new OrderItem(Guid.NewGuid(), "P", 1, Money.Create(1))));
    }

    [Fact]
    public void UpdateItemQuantity_Works()
    {
        var cid = Guid.NewGuid();
        var a = Address.Create("Main","City","Municipality","S1",null,"123");
        var phone = PhoneNumber.Create("+12345678901");
        var order = new Order(cid, "Client", phone, a, DateTime.UtcNow.AddHours(1));

        var productId = Guid.NewGuid();
        var item = new OrderItem(productId, "P", 2, Money.Create(5, "CUP"));
        order.AddItem(item);

        order.UpdateItemQuantity(productId, 5);
        Assert.Equal(5, order.Items.First().Quantity);
        Assert.Equal(25m, order.Total.Amount);
    }

    [Fact]
    public void Cancel_Order_SetsStatusCancelled()
    {
        var cid = Guid.NewGuid();
        var a = Address.Create("Main","City","Municipality","S1",null,"123");
        var phone = PhoneNumber.Create("+12345678901");
        var order = new Order(cid, "Client", phone, a, DateTime.UtcNow.AddHours(1));

        order.Cancel("Cliente pidió cancelar");
        Assert.Equal(RestoAdmin.Domain.Enums.OrderStatus.Cancelled, order.Status);
    }
}
