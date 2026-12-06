using MediatR;
using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Features.User;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.API.Extensions;

public static class DatabaseInitializationExtensions
{
    // Fallbacks only for a local run without configuration; the compose file passes
    // Seed__AdminPassword / Seed__AdminPhone from the .env file.
    private const string DefaultAdminPassword = "Admin123!";
    private const string DefaultAdminPhone = "+5350000000";

    // Si la config trae el placeholder de appsettings, no se registra nada.
    private const string PlaceholderApiKey = "CHANGE_ME_AGENT_API_KEY";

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

        // Deja el AGENT_API_KEY actual registrado como llave de este tenant, para
        // que el bot siga funcionando cuando la clave deje de ser global.
        await EnsureDefaultApiKeyAsync(configuration, services, defaultTenant);

        // IgnoreQueryFilters: el seed mira la tabla completa (todos los tenants),
        // no solo los usuarios del tenant recién fijado.
        if (await dbContext.Users.IgnoreQueryFilters().AnyAsync())
        {
            return;
        }

        var adminPassword = configuration["Seed:AdminPassword"] ?? DefaultAdminPassword;
        var adminPhone = configuration["Seed:AdminPhone"] ?? DefaultAdminPhone;

        var command = new CreateUserCommand(
            FullName: "admin",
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

    /// <summary>
    /// Registra el AGENT_API_KEY histórico como API key del tenant por defecto.
    ///
    /// Por qué: el bot de n8n manda hoy ese valor en X-Api-Key. Si el backend solo
    /// aceptara claves de la tabla, el bot se caería en el momento del despliegue.
    /// Con esto, la misma clave sigue funcionando pero ya ligada a ReiSushi, y la
    /// rama de compatibilidad del handler queda solo como red de seguridad.
    ///
    /// Es idempotente: si el hash ya existe, no hace nada.
    /// </summary>
    private static async Task EnsureDefaultApiKeyAsync(
        IConfiguration configuration,
        IServiceProvider services,
        Tenant tenant)
    {
        var plainKey = configuration["Seed:AgentApiKey"] ?? configuration["ApiKey"];

        if (string.IsNullOrWhiteSpace(plainKey) || plainKey == PlaceholderApiKey)
            return;

        var repository = services.GetRequiredService<ITenantApiKeyRepository>();
        var hash = TenantApiKey.HashKey(plainKey);

        if (await repository.ExistsAsync(tenant.Id, hash))
            return;

        // El TenantId lo pone el interceptor de sellado desde el scope actual.
        await repository.AddAsync(TenantApiKey.Create("Bot de WhatsApp", plainKey));
        Console.WriteLine($"API key del bot registrada para el tenant '{tenant.Slug}'.");
    }
}
