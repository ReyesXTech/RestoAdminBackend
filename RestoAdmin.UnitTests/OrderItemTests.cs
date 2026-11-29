using System;
using Xunit;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.UnitTests;

public class OrderItemTests
{
    [Fact]
    public void Constructor_Valid_CreatesItemAndCalculatesSubtotal()
    {
        var id = Guid.NewGuid();
        var price = Money.Create(12.5m, Currency.CUP);
        var item = new OrderItem(id, "Prod", 3, price);

        Assert.Equal(id, item.ProductId);
        Assert.Equal("Prod", item.ProductName);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(37.5m, item.CalculateSubtotal().Amount);
    }

    [Fact]
    public void Constructor_InvalidProductId_Throws()
    {
        var price = Money.Create(1, Currency.CUP);
        Assert.Throws<DomainValidationException>(() => new OrderItem(Guid.Empty, "P", 1, price));
    }

    [Fact]
    public void Constructor_EmptyName_Throws()
    {
        var price = Money.Create(1, Currency.CUP);
        Assert.Throws<DomainValidationException>(() => new OrderItem(Guid.NewGuid(), "", 1, price));
    }

    [Fact]
    public void Constructor_InvalidQuantity_Throws()
    {
        var price = Money.Create(1, Currency.CUP);
        Assert.Throws<DomainValidationException>(() => new OrderItem(Guid.NewGuid(), "P", 0, price));
    }
}
