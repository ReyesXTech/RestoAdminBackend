using Xunit;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.UnitTests;


public class PhoneNumberTests
{
    [Fact]
    public void Create_ValidCubanMobile_ReturnsPhoneNumber()
    {
        var p = PhoneNumber.Create("+5351234567");
        Assert.Equal("+5351234567", p.Value);
    }

    [Fact]
    public void Create_WithSpacesAndDashes_ReturnsNormalized()
    {
        var p = PhoneNumber.Create("+53 5 123-4567");
        Assert.Equal("+5351234567", p.Value);
    }

    [Fact]
    public void Create_StartsWith6_ReturnsValid()
    {
        var p = PhoneNumber.Create("+5361234567");
        Assert.Equal("+5361234567", p.Value);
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

    [Fact]
    public void Create_FixedLine_DoesNotThrow()
    {
        var ex = Record.Exception(() => PhoneNumber.Create("+5371234567"));
        Assert.Null(ex);
    }

    [Fact]
    public void Create_NonCubanNumber_DoesNotThrow()
    {
        var ex = Record.Exception(() => PhoneNumber.Create("+12345678901"));
        Assert.Null(ex);
    }

    [Fact]
    public void Create_WithoutPlus_Throws()
    {
        Assert.Throws<DomainValidationException>(() => PhoneNumber.Create("5351234567"));
    }
}