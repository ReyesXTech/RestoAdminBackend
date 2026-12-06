using Microsoft.EntityFrameworkCore;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Infrastructure.Persistence;
using RestoAdmin.Infrastructure.Persistence.Interceptors;
using RestoAdmin.Infrastructure.Services;

namespace RestoAdmin.IntegrationTests.Infrastructure;

/// <summary>
/// Base para los tests de aislamiento.
///
/// Corren contra una base PostgreSQL real (no en memoria): un filtro global mal
/// escrito se ve en SQL, no en un proveedor simulado. Lo correcto sería
/// Testcontainers (un contenedor efímero por ejecución); mientras no haya Docker
/// en CI, se usa la base de ensayo por cadena de conexión.
///
/// Cada test crea sus propios tenants con GUIDs aleatorios y los borra al final,
/// así no depende de los datos que ya haya en la base ni ensucia la de nadie.
/// </summary>
public abstract class MultiTenantTestBase : IAsyncLifetime
{
    private const string ConnectionStringVariable = "TESTS_CONNECTIONSTRING";
    private readonly string _connectionString;
    private readonly List<Guid> _createdTenants = new();

    protected MultiTenantTestBase()
    {
        _connectionString =
            Environment.GetEnvironmentVariable(ConnectionStringVariable)
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? throw new InvalidOperationException(
                $"Falta la cadena de conexión. Definí {ConnectionStringVariable} apuntando a una base " +
                "PostgreSQL con la migración de Fase 1 aplicada (por ejemplo restoadmin_mt_test).");
    }

    /// <summary>
    /// Crea un contexto igual que lo haría la API: con el interceptor de sellado y
    /// un <see cref="TenantContext"/> independiente por contexto.
    /// </summary>
    protected ApplicationDbContext NewContext(Guid? tenantId = null)
    {
        var tenantProvider = new TenantContext();
        if (tenantId is { } id)
            tenantProvider.Begin(id);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(_connectionString)
            .AddInterceptors(new TenantStampInterceptor(tenantProvider))
            .Options;

        return new ApplicationDbContext(options, tenantProvider);
    }

    /// <summary>Crea un restaurante de prueba y devuelve su Id.</summary>
    protected async Task<Guid> CreateTenantAsync(string prefix)
    {
        var tenant = new Tenant($"Test {prefix}", $"{prefix}-{Guid.NewGuid():N}");

        await using var context = NewContext();
        context.Tenants.Add(tenant);
        await context.SaveChangesAsync();

        _createdTenants.Add(tenant.Id);
        return tenant.Id;
    }

    protected static string UniqueName(string prefix = "prod") => $"{prefix}-{Guid.NewGuid():N}";

    protected static async Task<Guid> AddProductAsync(ApplicationDbContext context, string name)
    {
        var product = new Product(name, "descripción", "detalle", Money.Create(10), ProductCategory.Otros);
        context.Products.Add(product);
        await context.SaveChangesAsync();
        return product.Id;
    }

    public Task InitializeAsync() => Task.CompletedTask;

    /// <summary>
    /// Limpieza. Se borra en orden inverso a las FKs (RESTRICT hacia Tenants).
    /// Se usa SQL directo a propósito: los filtros globales esconderían las filas
    /// de otros tenants y el borrado quedaría a medias.
    /// </summary>
    public async Task DisposeAsync()
    {
        foreach (var tenantId in _createdTenants)
        {
            await using var context = NewContext();
            var db = context.Database;

            await db.ExecuteSqlInterpolatedAsync($"DELETE FROM \"IdempotencyKeys\" WHERE \"TenantId\" = {tenantId}");
            await db.ExecuteSqlInterpolatedAsync($"DELETE FROM \"OrderItems\" WHERE \"TenantId\" = {tenantId}");
            await db.ExecuteSqlInterpolatedAsync($"DELETE FROM \"Orders\" WHERE \"TenantId\" = {tenantId}");
            await db.ExecuteSqlInterpolatedAsync($"DELETE FROM \"Products\" WHERE \"TenantId\" = {tenantId}");
            await db.ExecuteSqlInterpolatedAsync($"DELETE FROM \"Customers\" WHERE \"TenantId\" = {tenantId}");
            await db.ExecuteSqlInterpolatedAsync($"DELETE FROM \"Users\" WHERE \"TenantId\" = {tenantId}");
            await db.ExecuteSqlInterpolatedAsync($"DELETE FROM \"CurrentExchangeRates\" WHERE \"TenantId\" = {tenantId}");
            await db.ExecuteSqlInterpolatedAsync($"DELETE FROM \"Tenants\" WHERE \"Id\" = {tenantId}");
        }
    }
}
