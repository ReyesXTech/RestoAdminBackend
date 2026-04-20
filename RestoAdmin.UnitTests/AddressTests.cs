using Xunit;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.UnitTests;

public class AddressTests
{
    [Fact]
    public void Create_Valid_ReturnsAddress()
    {
        var a = Address.Create("Main", "City", "Municipality", "S1", null, "123");
        Assert.Equal("Main", a.MainStreet);
        Assert.Equal("City", a.City);
        Assert.Equal("Municipality", a.Municipality);
    }

    [Fact]
    public void Create_MissingMainStreet_Throws()
    {
        Assert.Throws<DomainValidationException>(() =>
            Address.Create(string.Empty, "City", "Municipality", "S1", null, "123"));
    }

    [Fact]
    public void Create_WithOptionalFields_Works()
    {
        var a = Address.Create("Main", "City", "Municipality", "S1", "S2", "123", "Apto 1", "Cerca del parque");
        Assert.Equal("S2", a.Street2);
        Assert.Equal("Apto 1", a.ApartmentNumber);
        Assert.Equal("Cerca del parque", a.AdditionalInfo);
    }
}