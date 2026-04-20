using Xunit;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.Enums;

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
        var m = e.ConvertToCup(2, Currency.USD);
        Assert.Equal(Currency.CUP, m.Currency);
        Assert.Equal(49m, m.Amount);
    }

    [Fact]
    public void ConvertToCup_Unsupported_Throws()
    {
        // Arrange
        var exchangeRate = ExchangeRate.Create(24.5m, 27.1m);
        var unsupportedCurrency = (Currency)999; // Valor no definido en el enum

        // Act & Assert
        Assert.Throws<DomainException>(() => exchangeRate.ConvertToCup(1, unsupportedCurrency));
    }
}
