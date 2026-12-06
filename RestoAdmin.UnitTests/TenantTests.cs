using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.UnitTests;

public class TenantTests
{
    [Theory]
    [InlineData("  Rei Sushi! ", "rei-sushi")]
    [InlineData("Café Núñez", "cafe-nunez")]
    [InlineData("La ComarKa", "la-comarka")]
    [InlineData("a---b", "a-b")]
    [InlineData("--borde--", "borde")]
    [InlineData("Pizza 24/7", "pizza-24-7")]
    public void NormalizeSlug_ConvierteEnUrlLimpia(string input, string expected)
    {
        Assert.Equal(expected, Tenant.NormalizeSlug(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!!!")]
    public void NormalizeSlug_Vacio_Lanza(string input)
    {
        Assert.Throws<DomainValidationException>(() => Tenant.NormalizeSlug(input));
    }

    [Fact]
    public void NormalizeSlug_Reservado_Lanza()
    {
        // "api" como slug rompería el enrutamiento por subdominio.
        Assert.Throws<DomainValidationException>(() => Tenant.NormalizeSlug("api"));
        Assert.Throws<DomainValidationException>(() => Tenant.NormalizeSlug("ADMIN"));
    }

    [Fact]
    public void NormalizeSlug_DemasiadoLargo_Lanza()
    {
        var largo = new string('a', Tenant.MaxSlugLength + 1);
        Assert.Throws<DomainValidationException>(() => Tenant.NormalizeSlug(largo));
    }

    [Fact]
    public void NuevoTenant_EmpiezaEnTrialConAcceso()
    {
        var tenant = new Tenant("Rei Sushi", "rei-sushi");

        Assert.Equal(TenantStatus.Trial, tenant.Status);
        Assert.True(tenant.HasAccess);
        Assert.Equal("America/Havana", tenant.TimeZone);
    }

    [Fact]
    public void Suspender_QuitaElAcceso()
    {
        var tenant = new Tenant("Rei Sushi", "rei-sushi");
        tenant.Activate();

        Assert.True(tenant.HasAccess);

        tenant.Suspend();

        Assert.Equal(TenantStatus.Suspended, tenant.Status);
        Assert.False(tenant.HasAccess);
    }

    [Fact]
    public void NombreVacio_Lanza()
    {
        Assert.Throws<DomainValidationException>(() => new Tenant("  ", "rei-sushi"));
    }
}
