using Xunit;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.UnitTests;

public class ProductTests
{
    [Fact]
    public void CreateProduct_Valid_Succeeds()
    {
        var p = new Product("P","Desc","Detail", Money.Create(10, Currency.CUP), ProductCategory.Otros);
        Assert.Equal("P", p.Name);
        Assert.True(p.IsActive);
    }

    [Fact]
    public void UpdateDetails_KeepBusinessRules()
    {
        var p = new Product("P","Desc","Detail", Money.Create(10, Currency.CUP), ProductCategory.Ensaladas);
        p.UpdateDetails("New","NewDesc","NewDetail", Money.Create(5, Currency.CUP), ProductCategory.Pizza);
        Assert.Equal("New", p.Name);
        Assert.Equal(ProductCategory.Pizza, p.Category);
    }

    [Fact]
    public void Disable_Enable_Works()
    {
        var p = new Product("P","Desc","Detail", Money.Create(10, Currency.CUP), ProductCategory.Otros);
        p.Disable();
        Assert.False(p.IsActive);
        p.Enable();
        Assert.True(p.IsActive);
    }
}
