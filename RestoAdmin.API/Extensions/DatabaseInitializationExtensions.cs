using MediatR;
using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Features.User;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.API.Extensions;

public static class DatabaseInitializationExtensions
{
    // Fallbacks only for a local run without configuration; the compose file passes
    // Seed__AdminPassword / Seed__AdminPhone from the .env file.
    private const string DefaultAdminPassword = "Admin123!";
    private const string DefaultAdminPhone = "+5350000000";

    public static async Task InitializeDatabaseAsync(this IApplicationBuilder app)
    {
        using var scope = app.ApplicationServices.CreateScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<ApplicationDbContext>();
        var mediator = services.GetRequiredService<ISender>();
        var configuration = services.GetRequiredService<IConfiguration>();

        // Apply pending migrations on startup.
        await dbContext.Database.MigrateAsync();

        // Create the initial admin user only when the table is empty.
        if (await dbContext.Users.AnyAsync())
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
            Console.WriteLine("Initial admin user created.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Could not create the initial admin user: {ex.Message}");
        }
    }
}
