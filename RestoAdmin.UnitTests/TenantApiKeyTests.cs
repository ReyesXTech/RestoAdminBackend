using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.UnitTests;

public class TenantApiKeyTests
{
    [Fact]
    public void HashKey_EsDeterminista()
    {
        const string key = "una-clave-de-prueba-suficientemente-larga";

        var first = TenantApiKey.HashKey(key);
        var second = TenantApiKey.HashKey(key);

        Assert.Equal(first, second);
        Assert.Equal(TenantApiKey.HashLength, first.Length); // SHA-256 en hex
    }

    [Fact]
    public void HashKey_DistintasClaves_ProducenDistintoHash()
    {
        Assert.NotEqual(TenantApiKey.HashKey("clave-1"), TenantApiKey.HashKey("clave-2"));
    }

    [Fact]
    public void HashKey_NoRevelaLaClaveOriginal()
    {
        const string key = "clave-secreta-que-no-debe-aparecer";

        var hash = TenantApiKey.HashKey(key);

        Assert.DoesNotContain("clave-secreta", hash, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Create_GuardaHashYPrefijo_PeroNoLaClave()
    {
        const string key = "abcdefgh12345678";

        var entity = TenantApiKey.Create("Bot principal", key);

        Assert.Equal(TenantApiKey.HashKey(key), entity.KeyHash);
        Assert.Equal("abcdefgh…", entity.KeyPrefix);
        Assert.True(entity.IsActive);
        Assert.Null(entity.LastUsedAtUtc);
    }

    [Fact]
    public void Create_SinNombre_Lanza()
    {
        Assert.Throws<DomainValidationException>(() => TenantApiKey.Create("  ", "clave"));
    }

    [Fact]
    public void Create_SinClave_Lanza()
    {
        Assert.Throws<DomainValidationException>(() => TenantApiKey.Create("Bot", "  "));
    }

    [Fact]
    public void Revoke_DesactivaYRegistraLaFecha()
    {
        var entity = TenantApiKey.Create("Bot", "clave-de-prueba");
        var now = DateTime.UtcNow;

        entity.Revoke(now);

        Assert.False(entity.IsActive);
        Assert.Equal(now, entity.RevokedAtUtc);
    }
}
