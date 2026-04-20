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
    public void Create_NonCubanNumber_Throws()
    {
        Assert.Throws<DomainValidationException>(() => PhoneNumber.Create("+12345678901"));
    }

    [Fact]
    public void Create_FixedLine_Throws()
    {
        // Número fijo cubano (empieza con 7) no permitido
        Assert.Throws<DomainValidationException>(() => PhoneNumber.Create("+5371234567"));
    }

    [Fact]
    public void Create_WithoutPlus_Throws()
    {
        Assert.Throws<DomainValidationException>(() => PhoneNumber.Create("5351234567"));
    }
}