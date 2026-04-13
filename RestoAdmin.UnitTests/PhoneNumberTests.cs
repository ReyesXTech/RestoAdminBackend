using Xunit;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.UnitTests;

public class PhoneNumberTests
{
    [Fact]
    public void Create_ValidPhone_ReturnsPhoneNumber()
    {
        var p = PhoneNumber.Create("+12345678901");
        Assert.Equal("+12345678901", p.Value);
    }

    [Fact]
    public void Create_Empty_Throws()
    {
        Assert.Throws<DomainValidationException>(() => PhoneNumber.Create(string.Empty));
    }

    [Fact]
    public void Create_InvalidFormat_Throws()
    {
        Assert.Throws<DomainValidationException>(() => PhoneNumber.Create("not-a-phone"));
    }
}
