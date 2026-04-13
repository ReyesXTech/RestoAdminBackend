using Xunit;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.UnitTests;

public class ExchangeRateTests
{
    [Fact]
    public void Create_Valid_Succeeds()
    {
        var e = ExchangeRate.Create(24.5m, 27.1m);
        Assert.Equal(24.5m, e.UsdToCup);
    }

    [Fact]
    public void Create_Invalid_Throws()
    {
        Assert.Throws<DomainValidationException>(() => ExchangeRate.Create(0, 5));
    }

    [Fact]
    public void ConvertToCup_USD_ReturnsMoney()
    {
        var e = ExchangeRate.Create(24.5m, 27.1m);
        var m = e.ConvertToCup(2, "USD");
        Assert.Equal("CUP", m.Currency);
        Assert.Equal(49m, m.Amount);
    }

    [Fact]
    public void ConvertToCup_Unsupported_Throws()
    {
        var e = ExchangeRate.Create(24.5m, 27.1m);
        Assert.Throws<DomainException>(() => e.ConvertToCup(1, "BTC"));
    }
}
