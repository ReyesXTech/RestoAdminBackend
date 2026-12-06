using MediatR;
using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Features.User;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.API.Extensions;

public static class DatabaseInitializationExtensions
{
    // Fallbacks only for a local run without configuration; the compose file passes
    // Seed__AdminPassword / Seed__AdminPhone / Seed__AdminEmail from the .env file.
    private const string DefaultAdminPassword = "Admin123!";
    private const string DefaultAdminPhone = "+5350000000";

    // Email del administrador inicial. Es el identificador de login del SaaS.
    private const string DefaultAdminEmail = "admin@restoadmin.local";

    public static async Task InitializeDatabaseAsync(this IApplicationBuilder app)
    {
        using var scope = app.ApplicationServices.CreateScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<ApplicationDbContext>();
        var mediator = services.GetRequiredService<ISender>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var tenantRepository = services.GetRequiredService<ITenantRepository>();
        var tenantScope = services.GetRequiredService<ITenantScope>();

        // Apply pending migrations on startup.
        await dbContext.Database.MigrateAsync();

        // ── Operación de sistema: fijamos el tenant "ReiSushi" ────────────────
        // Sin esto, el interceptor de sellado rechazaría el INSERT del admin
        // (no hay JWT ni cabecera en el arranque) y el filtro global escondería
        // al usuario existente.
        var defaultTenant = await tenantRepository.GetByIdAsync(DefaultTenant.Id)
                            ?? await tenantRepository.GetBySlugAsync(DefaultTenant.Slug);

        if (defaultTenant is null)
        {
            Console.WriteLine(
                "No se encontró el tenant inicial (rei-sushi). " +
                "Revisá que la migración de Fase 1 se haya aplicado.");
            return;
        }

        tenantScope.Begin(defaultTenant.Id, defaultTenant.Slug);

        // Nota: la llave de servicio del bot NO se registra en TenantApiKeys.
        // Se comprueba desde configuración y puede actuar en nombre de cualquier
        // restaurante (el tenant llega en la cabecera X-Tenant-Id). Registrarla
        // como llave de un tenant la dejaría atada a ese restaurante.

        // IgnoreQueryFilters: el seed mira la tabla completa (todos los tenants),
        // no solo los usuarios del tenant recién fijado.
        if (await dbContext.Users.IgnoreQueryFilters().AnyAsync())
        {
            return;
        }

        var adminPassword = configuration["Seed:AdminPassword"] ?? DefaultAdminPassword;
        var adminPhone = configuration["Seed:AdminPhone"] ?? DefaultAdminPhone;
        var adminEmail = configuration["Seed:AdminEmail"] ?? DefaultAdminEmail;

        var command = new CreateUserCommand(
            FullName: "admin",
            Email: adminEmail,
            Phone: adminPhone,
            Role: UserRole.Admin,
            Password: adminPassword
        );

        try
        {
            await mediator.Send(command);
            Console.WriteLine($"Initial admin user created for tenant '{defaultTenant.Slug}'.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Could not create the initial admin user: {ex.Message}");
        }
    }
}
