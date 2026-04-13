using Xunit;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.UnitTests;

public class MoneyTests
{
    [Fact]
    public void Create_Valid_ReturnsMoney()
    {
        var m = Money.Create(12.345m, "CUP");
        Assert.Equal(12.35m, m.Amount);
        Assert.Equal("CUP", m.Currency);
    }

    [Fact]
    public void Create_Negative_Throws()
    {
        Assert.Throws<DomainValidationException>(() => Money.Create(-1, "CUP"));
    }

    [Fact]
    public void Create_UnsupportedCurrency_Throws()
    {
        Assert.Throws<DomainValidationException>(() => Money.Create(1, "BTC"));
    }

    [Fact]
    public void Add_SameCurrency_Works()
    {
        var a = Money.Create(10, "USD");
        var b = Money.Create(5, "USD");
        var c = a.Add(b);
        Assert.Equal(15m, c.Amount);
    }

    [Fact]
    public void Add_DifferentCurrency_Throws()
    {
        var a = Money.Create(10, "USD");
        var b = Money.Create(5, "CUP");
        Assert.Throws<RestoAdmin.Domain.Exceptions.DomainException>(() => a.Add(b));
    }
}
