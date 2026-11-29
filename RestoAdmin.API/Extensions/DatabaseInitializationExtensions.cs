using MediatR;
using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Features.User;
using RestoAdmin.Domain.Enums; // Asegura que UserRole se resuelva
using RestoAdmin.Infrastructure.Persistence;
// Nota: Si tu IDE marca error en CreateUserCommand, añade el using de tu carpeta de Commands, 
// por ejemplo: using RestoAdmin.Application.Features.Users.Commands;

namespace RestoAdmin.API.Extensions;

public static class DatabaseInitializationExtensions
{
    public static async Task InitializeDatabaseAsync(this IApplicationBuilder app)
    {
        using var scope = app.ApplicationServices.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var mediator = scope.ServiceProvider.GetRequiredService<ISender>();

        // 1. Aplicar migraciones pendientes automáticamente al arrancar
        await dbContext.Database.MigrateAsync();

        // 2. Crear el usuario admin inicial si la tabla de usuarios está vacía
        if (!await dbContext.Users.AnyAsync())
        {
            var command = new CreateUserCommand(
                FullName: "admin",
                Phone: "+5350000000", // Número genérico para el repo público
                Role: UserRole.Admin,
                Password: "Admin123!"
            );

            try
            {
                await mediator.Send(command);
                Console.WriteLine("✅ Usuario admin inicial creado correctamente en la base de datos.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ No se pudo crear el usuario admin inicial: {ex.Message}");
            }
        }
    }
}