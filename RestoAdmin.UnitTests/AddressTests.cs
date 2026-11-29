using Xunit;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.UnitTests;

public class AddressTests
{
    [Fact]
    public void Create_Valid_ReturnsAddress()
    {
        var a = Address.Create("La Habana", "Plaza", "Calle 23 #456 e/ L y M");
        Assert.Equal("La Habana", a.City);
        Assert.Equal("Plaza", a.Municipality);
        Assert.Equal("Calle 23 #456 e/ L y M", a.Street);
        Assert.Null(a.AdditionalInfo);
    }

    [Fact]
    public void Create_MissingCity_Throws()
    {
        Assert.Throws<DomainValidationException>(() =>
            Address.Create(string.Empty, "Plaza", "Calle 23"));
    }

    [Fact]
    public void Create_MissingMunicipality_Throws()
    {
        Assert.Throws<DomainValidationException>(() =>
            Address.Create("La Habana", "", "Calle 23"));
    }

    [Fact]
    public void Create_MissingStreet_Throws()
    {
        Assert.Throws<DomainValidationException>(() =>
            Address.Create("La Habana", "Plaza", ""));
    }

    [Fact]
    public void Create_WithAdditionalInfo_Works()
    {
        var a = Address.Create("La Habana", "Plaza", "Calle 23", "Cerca del parque");
        Assert.Equal("Cerca del parque", a.AdditionalInfo);
    }

    [Fact]
    public void ToString_ReturnsFormattedAddress()
    {
        var a = Address.Create("La Habana", "Plaza", "Calle 23 #456", "Apto 3B");
        var str = a.ToString();
        Assert.Contains("Calle 23 #456", str);
        Assert.Contains("Plaza", str);
        Assert.Contains("La Habana", str);
        Assert.Contains("Apto 3B", str);
    }
}