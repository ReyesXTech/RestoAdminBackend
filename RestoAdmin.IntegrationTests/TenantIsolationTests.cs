using Microsoft.EntityFrameworkCore;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Infrastructure.Persistence;
using RestoAdmin.IntegrationTests.Infrastructure;

namespace RestoAdmin.IntegrationTests;

/// <summary>
/// Los casos que el doc 01 §9 marca como obligatorios. Son el seguro contra el
/// peor bug posible de un SaaS: que un restaurante vea datos de otro.
/// </summary>
public class TenantIsolationTests : MultiTenantTestBase
{
    [Fact]
    public async Task SinTenant_NoSeVeNada()
    {
        // Dato real de un restaurante cualquiera.
        var tenantId = await CreateTenantAsync("nt");
        await using (var seeded = NewContext(tenantId))
        {
            await AddProductAsync(seeded, UniqueName());
        }

        // Una petición sin tenant (login, job mal hecho, token sin claim) no debe
        // ver NADA, ni siquiera la tabla entera.
        await using var anonymous = NewContext();

        Assert.Equal(0, await anonymous.Products.CountAsync());
    }

    [Fact]
    public async Task CadaTenant_SoloVeSusProductos()
    {
        var tenantA = await CreateTenantAsync("a");
        var tenantB = await CreateTenantAsync("b");

        var nameA = UniqueName();
        var nameB = UniqueName();

        await using (var ctxA = NewContext(tenantA))
            await AddProductAsync(ctxA, nameA);

        await using (var ctxB = NewContext(tenantB))
            await AddProductAsync(ctxB, nameB);

        await using var readA = NewContext(tenantA);

        Assert.True(await readA.Products.AnyAsync(p => p.Name == nameA));
        Assert.False(await readA.Products.AnyAsync(p => p.Name == nameB));
    }

    [Fact]
    public async Task PedirPorIdUnRecursoDeOtroTenant_DevuelveNull_NoError()
    {
        var tenantA = await CreateTenantAsync("a");
        var tenantB = await CreateTenantAsync("b");

        Guid productBId;
        await using (var ctxB = NewContext(tenantB))
            productBId = await AddProductAsync(ctxB, UniqueName());

        await using var readA = NewContext(tenantA);

        // null → el endpoint responde 404, no 403. Un 403 confirmaría que el
        // recurso existe, y eso ya es información filtrada.
        var found = await readA.Products.FirstOrDefaultAsync(p => p.Id == productBId);

        Assert.Null(found);
    }

    [Fact]
    public async Task GuardarSinTenant_LanzaError_NoGuardaHuerfano()
    {
        await using var context = NewContext();
        var product = new Product(UniqueName(), "d", "dd", Money.Create(5), ProductCategory.Otros);
        context.Products.Add(product);

        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task AlInsertar_SeIgnoraElTenantIdQueVengaEnElPayload()
    {
        var tenantA = await CreateTenantAsync("a");
        var tenantB = await CreateTenantAsync("b");

        // Simula el ataque: el cliente manda el tenantId del restaurante B.
        var product = new Product(UniqueName(), "d", "dd", Money.Create(5), ProductCategory.Otros)
        {
            TenantId = tenantB
        };

        await using (var ctxA = NewContext(tenantA))
        {
            ctxA.Products.Add(product);
            await ctxA.SaveChangesAsync();
        }

        // Se guardó con A...
        await using (var readA = NewContext(tenantA))
            Assert.NotNull(await readA.Products.FirstOrDefaultAsync(p => p.Id == product.Id));

        // ...y B no lo ve.
        await using (var readB = NewContext(tenantB))
            Assert.Null(await readB.Products.FirstOrDefaultAsync(p => p.Id == product.Id));
    }

    [Fact]
    public async Task NoSePuedeMoverUnaFilaAOtroTenantConUnUpdate()
    {
        var tenantA = await CreateTenantAsync("a");
        var tenantB = await CreateTenantAsync("b");

        Guid productId;
        await using (var ctxA = NewContext(tenantA))
            productId = await AddProductAsync(ctxA, UniqueName());

        await using var update = NewContext(tenantA);
        var product = await update.Products.FirstAsync(p => p.Id == productId);
        product.TenantId = tenantB;

        await Assert.ThrowsAsync<InvalidOperationException>(() => update.SaveChangesAsync());
    }

    [Fact]
    public async Task LaMismaIdempotencyKey_EnDosTenants_NoSePisan()
    {
        var tenantA = await CreateTenantAsync("a");
        var tenantB = await CreateTenantAsync("b");
        var key = Guid.NewGuid().ToString();

        foreach (var tenantId in new[] { tenantA, tenantB })
        {
            await using var context = NewContext(tenantId);
            context.IdempotencyKeys.Add(new IdempotencyKey
            {
                Key = key,
                ResponseBody = "{\"ok\":true}",
                StatusCode = 200,
                CreatedAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = DateTime.UtcNow.AddHours(1)
            });
            await context.SaveChangesAsync();
        }

        await using var all = NewContext();

        // IgnoreQueryFilters solo para contar: el punto es que existen las dos,
        // no que una petición normal las vea.
        var count = await all.IdempotencyKeys.IgnoreQueryFilters().CountAsync(k => k.Key == key);

        Assert.Equal(2, count);
    }
}
