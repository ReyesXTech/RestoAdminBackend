using Microsoft.EntityFrameworkCore;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Repositories;
using RestoAdmin.IntegrationTests.Infrastructure;

namespace RestoAdmin.IntegrationTests;

/// <summary>
/// La API key es lo que resuelve el restaurante cuando llama el bot. Si esta
/// búsqueda se equivoca, el bot de un restaurante escribiría pedidos en otro:
/// es el punto más delicado de la cadena de autenticación del bot.
/// </summary>
public class TenantApiKeyTests : MultiTenantTestBase
{
    private static string NewKey(string prefix) => $"{prefix}-{Guid.NewGuid():N}-{Guid.NewGuid():N}";

    [Fact]
    public async Task CadaClave_ResuelveSuPropioTenant()
    {
        var tenantA = await CreateTenantAsync("ka");
        var tenantB = await CreateTenantAsync("kb");
        var keyA = NewKey("a");
        var keyB = NewKey("b");

        await using (var ctxA = NewContext(tenantA))
            await new TenantApiKeyRepository(ctxA).AddAsync(TenantApiKey.Create("bot A", keyA));

        await using (var ctxB = NewContext(tenantB))
            await new TenantApiKeyRepository(ctxB).AddAsync(TenantApiKey.Create("bot B", keyB));

        // La búsqueda ocurre SIN tenant: es la clave la que lo determina.
        await using var anonymous = NewContext();
        var repository = new TenantApiKeyRepository(anonymous);

        var foundA = await repository.FindActiveByHashAsync(TenantApiKey.HashKey(keyA));
        var foundB = await repository.FindActiveByHashAsync(TenantApiKey.HashKey(keyB));

        Assert.NotNull(foundA);
        Assert.NotNull(foundB);
        Assert.Equal(tenantA, foundA!.TenantId);
        Assert.Equal(tenantB, foundB!.TenantId);
    }

    [Fact]
    public async Task ClaveDesconocida_NoResuelveNada()
    {
        await using var context = NewContext();

        var found = await new TenantApiKeyRepository(context)
            .FindActiveByHashAsync(TenantApiKey.HashKey(NewKey("desconocida")));

        Assert.Null(found);
    }

    [Fact]
    public async Task ClaveRevocada_DejaDeResolver()
    {
        var tenantId = await CreateTenantAsync("kr");
        var plainKey = NewKey("r");

        await using (var context = NewContext(tenantId))
        {
            var repository = new TenantApiKeyRepository(context);
            var entity = TenantApiKey.Create("bot", plainKey);
            await repository.AddAsync(entity);

            entity.Revoke(DateTime.UtcNow);
            await context.SaveChangesAsync();
        }

        await using var anonymous = NewContext();
        var found = await new TenantApiKeyRepository(anonymous)
            .FindActiveByHashAsync(TenantApiKey.HashKey(plainKey));

        Assert.Null(found);
    }

    [Fact]
    public async Task Exists_SoloVerdaderoParaElTenantDondeSeRegistro()
    {
        var tenantA = await CreateTenantAsync("ea");
        var tenantB = await CreateTenantAsync("eb");
        var plainKey = NewKey("e");

        await using (var ctxA = NewContext(tenantA))
            await new TenantApiKeyRepository(ctxA).AddAsync(TenantApiKey.Create("bot", plainKey));

        await using var context = NewContext();
        var repository = new TenantApiKeyRepository(context);
        var hash = TenantApiKey.HashKey(plainKey);

        Assert.True(await repository.ExistsAsync(tenantA, hash));
        Assert.False(await repository.ExistsAsync(tenantB, hash));
    }

    [Fact]
    public async Task LaClaveDesconocida_NoApareceEnNingunListadoDeTenant()
    {
        var tenantId = await CreateTenantAsync("lk");
        var plainKey = NewKey("l");

        await using (var context = NewContext(tenantId))
            await new TenantApiKeyRepository(context).AddAsync(TenantApiKey.Create("bot", plainKey));

        await using var read = NewContext();
        var keys = await new TenantApiKeyRepository(read).GetByTenantAsync(tenantId);

        Assert.Single(keys);
        Assert.Equal("bot", keys[0].Name);

        // Lo que se lista nunca es la clave, solo su prefijo y su hash.
        Assert.NotEqual(plainKey, keys[0].KeyHash);
        Assert.StartsWith(plainKey[..8], keys[0].KeyPrefix);
    }
}
