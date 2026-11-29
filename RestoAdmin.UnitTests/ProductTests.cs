using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;
using Xunit;

namespace RestoAdmin.UnitTests;

public class ProductTests
{
    [Fact]
    public void CreateProduct_Valid_Succeeds()
    {
        var p = new Product("P", "Desc", "Detail", Money
            .Create(10, Currency.CUP), ProductCategory.Otros);
        Assert.Equal("P", p.Name);
        Assert.True(p.IsActive);
    }

    [Fact]
    public void CreateProduct_WithEmptyName_ThrowsException()
    {
        Assert.Throws<DomainValidationException>(() =>
            new Product("", "Desc", "Detail", Money
            .Create(10, Currency.CUP), ProductCategory.Otros));
    }

    [Fact]
    public void CreateProduct_WithNullDescription_ThrowsException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new Product("P", null!, "Detail", Money
            .Create(10, Currency.CUP), ProductCategory.Otros));
    }

    [Fact]
    public void CreateProduct_WithNullPrice_ThrowsException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new Product("P", "Desc", "Detail", null!, ProductCategory.Otros));
    }

    [Fact]
    public void CreateProduct_WithNullDetailDescription_ThrowsException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new Product("P", "Desc", null!, Money
            .Create(10, Currency.CUP), ProductCategory.Otros));
    }

    [Fact]
    public void UpdateDetails_KeepBusinessRules()
    {
        var p = new Product("P", "Desc", "Detail", Money.Create(10, Currency.CUP), ProductCategory.Ensaladas);
        p.UpdateDetails("New", "NewDesc", "NewDetail", Money.Create(5, Currency.CUP), ProductCategory.Pizzas);
        Assert.Equal("New", p.Name);
        Assert.Equal(ProductCategory.Pizzas, p.Category);
    }

    [Fact]
    public void Disable_Enable_Works()
    {
        var p = new Product("P", "Desc", "Detail", Money.Create(10, Currency.CUP), ProductCategory.Otros);
        p.Disable();
        Assert.False(p.IsActive);
        p.Enable();
        Assert.True(p.IsActive);
    }
}