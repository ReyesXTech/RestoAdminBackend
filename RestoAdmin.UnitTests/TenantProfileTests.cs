using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.UnitTests;

public class TenantProfileTests
{
    private static TenantProfileData EmptyProfile() => new(
        Description: null,
        Cuisine: null,
        PriceRange: null,
        AddressCity: null,
        AddressMunicipality: null,
        AddressStreet: null,
        AddressReference: null,
        AddressCountry: null,
        PostalCode: null,
        Latitude: null,
        Longitude: null,
        PublicPhone: null,
        WhatsApp: null,
        PublicEmail: null,
        Website: null,
        Instagram: null,
        Facebook: null,
        OpeningHoursJson: null,
        LogoUrl: null,
        CoverUrl: null,
        DeliveryFee: null,
        MinimumOrder: null,
        DeliveryZones: null,
        CourierEnabled: false);

    [Fact]
    public void NuevoTenant_ProfileVacio_Y_RepartoApagado()
    {
        var tenant = new Tenant("Rei Sushi", "rei-sushi");

        Assert.Null(tenant.Description);
        Assert.Null(tenant.Latitude);
        Assert.Null(tenant.PublicPhone);
        Assert.False(tenant.CourierEnabled);
    }

    [Fact]
    public void UpdateProfile_GuardaYNormaliza()
    {
        var tenant = new Tenant("Rei Sushi", "rei-sushi");

        tenant.UpdateProfile(EmptyProfile() with
        {
            Description = "  Sushi y cocina japonesa  ",
            Latitude = 23.1136,
            Longitude = -82.3666,
            PublicPhone = "+53 5 550 0100",
            OpeningHoursJson = "[{\"day\":\"mon\",\"closed\":false,\"open\":\"09:00\",\"close\":\"22:00\"}]",
            CourierEnabled = true,
        });

        Assert.Equal("Sushi y cocina japonesa", tenant.Description);
        Assert.Equal(23.1136, tenant.Latitude);
        Assert.Equal(-82.3666, tenant.Longitude);
        Assert.Equal("+53 5 550 0100", tenant.PublicPhone);
        Assert.True(tenant.CourierEnabled);
    }

    [Fact]
    public void UpdateProfile_LatitudFueraDeRango_Lanza()
    {
        var tenant = new Tenant("Rei Sushi", "rei-sushi");

        Assert.Throws<DomainValidationException>(() =>
            tenant.UpdateProfile(EmptyProfile() with { Latitude = -91, Longitude = -82.3 }));
    }

    [Fact]
    public void UpdateProfile_CoordenadaIncompleta_Lanza()
    {
        var tenant = new Tenant("Rei Sushi", "rei-sushi");

        Assert.Throws<DomainValidationException>(() =>
            tenant.UpdateProfile(EmptyProfile() with { Latitude = 23.1 }));
    }

    [Fact]
    public void UpdateProfile_EmailInvalido_Lanza()
    {
        var tenant = new Tenant("Rei Sushi", "rei-sushi");

        Assert.Throws<DomainValidationException>(() =>
            tenant.UpdateProfile(EmptyProfile() with { PublicEmail = "no-es-email" }));
    }

    [Fact]
    public void UpdateProfile_UrlInvalida_Lanza()
    {
        var tenant = new Tenant("Rei Sushi", "rei-sushi");

        Assert.Throws<DomainValidationException>(() =>
            tenant.UpdateProfile(EmptyProfile() with { Website = "instagram.com/reisushi" }));
    }

    [Fact]
    public void UpdateProfile_HorarioJsonInvalido_Lanza()
    {
        var tenant = new Tenant("Rei Sushi", "rei-sushi");

        Assert.Throws<DomainValidationException>(() =>
            tenant.UpdateProfile(EmptyProfile() with { OpeningHoursJson = "no-es-json" }));
    }

    [Fact]
    public void UpdateProfile_CamposOpcionalesNulos_NoLanza()
    {
        var tenant = new Tenant("Rei Sushi", "rei-sushi");

        tenant.UpdateProfile(EmptyProfile());

        Assert.Null(tenant.Description);
        Assert.Null(tenant.AddressStreet);
        Assert.Null(tenant.Latitude);
        Assert.False(tenant.CourierEnabled);
    }

    [Fact]
    public void UpdateProfile_ZonasValidas_GuardaJson()
    {
        var tenant = new Tenant("Rei Sushi", "rei-sushi");

        tenant.UpdateProfile(EmptyProfile() with
        {
            DeliveryZones = "[{\"place\":\"Vedado\",\"fee\":150,\"etaMinutes\":30,\"minimumOrder\":500}]",
        });

        Assert.Contains("Vedado", tenant.DeliveryZones);
    }

    [Fact]
    public void UpdateProfile_ZonaSinLugar_Lanza()
    {
        var tenant = new Tenant("Rei Sushi", "rei-sushi");

        Assert.Throws<DomainValidationException>(() =>
            tenant.UpdateProfile(EmptyProfile() with
            {
                DeliveryZones = "[{\"fee\":150}]",
            }));
    }

    [Fact]
    public void UpdateProfile_ZonaSinCosto_Lanza()
    {
        var tenant = new Tenant("Rei Sushi", "rei-sushi");

        Assert.Throws<DomainValidationException>(() =>
            tenant.UpdateProfile(EmptyProfile() with
            {
                DeliveryZones = "[{\"place\":\"Vedado\"}]",
            }));
    }
}
