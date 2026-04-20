using Xunit;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.UnitTests;

public class MoneyTests
{
    [Fact]
    public void Create_Valid_ReturnsMoney()
    {
        var m = Money.Create(12.345m, Currency.CUP);
        Assert.Equal(12.35m, m.Amount);
        Assert.Equal(Currency.CUP, m.Currency);
    }

    [Fact]
    public void Create_Negative_Throws()
    {
        Assert.Throws<DomainValidationException>(() => Money.Create(-1, Currency.CUP));
    }

    [Fact]
    public void Create_WithEnum_Works()
    {
        var money = Money.Create(10, Currency.USD);
        Assert.Equal(10m, money.Amount);
        Assert.Equal(Currency.USD, money.Currency);
    }

    [Fact]
    public void Add_SameCurrency_Works()
    {
        var a = Money.Create(10, Currency.USD);
        var b = Money.Create(5, Currency.USD);
        var c = a.Add(b);
        Assert.Equal(15m, c.Amount);
        Assert.Equal(Currency.USD, c.Currency);
    }

    [Fact]
    public void Add_DifferentCurrency_Throws()
    {
        var a = Money.Create(10, Currency.USD);
        var b = Money.Create(5, Currency.CUP);
        Assert.Throws<DomainException>(() => a.Add(b));
    }
}