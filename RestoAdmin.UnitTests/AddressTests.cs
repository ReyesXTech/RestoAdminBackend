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
    }

    [Fact]
    public void Create_MissingMainStreet_Throws()
    {
        Assert.Throws<DomainValidationException>(() => Address.Create(string.Empty, "City", "Municipality", "S1", null, "123"));
    }
}
