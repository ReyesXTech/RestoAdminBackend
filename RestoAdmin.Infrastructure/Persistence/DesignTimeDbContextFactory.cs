using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using RestoAdmin.Application.Abstractions.Services;

namespace RestoAdmin.Infrastructure.Persistence;

/// <summary>
/// Permite ejecutar <c>dotnet ef migrations add</c> sin arrancar la API.
///
/// Hace falta porque <see cref="ApplicationDbContext"/> ahora pide un
/// <see cref="ITenantProvider"/> en el constructor, y la herramienta de EF no
/// sabe construirlo por su cuenta.
///
/// El proveedor de diseño no resuelve ningún tenant: las migraciones solo
/// describen el esquema, no leen datos filtrados.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5433;Database=restoadmin;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ApplicationDbContext(options, new DesignTimeTenantProvider());
    }

    private sealed class DesignTimeTenantProvider : ITenantProvider
    {
        public Guid? TenantId => null;
        public string? Slug => null;
        public bool IsResolved => false;
    }
}
