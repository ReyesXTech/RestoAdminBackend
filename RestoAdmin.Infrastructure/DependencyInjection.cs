using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Infrastructure.Persistence;
using RestoAdmin.Infrastructure.Repositories;
using RestoAdmin.Infrastructure.Services;

namespace RestoAdmin.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Registrar DbContext con PostgreSQL
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorCodesToAdd: null);
            });
            // Opcional: logging de queries en desarrollo
            #if DEBUG
            options.EnableSensitiveDataLogging();
            options.EnableDetailedErrors();
            #endif
        });

        // Registrar repositorios
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICurrentExchangeRateRepository, CurrentExchangeRateRepository>();

        // Registrar servicios de infraestructura
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IDateTimeProvider, DateTimeProvider>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IDraftOrderRepository, DraftOrderRepository>();
        services.AddScoped<IDateTimeProvider, DateTimeProvider>();
        services.AddScoped<ITokenBlacklistRepository, TokenBlacklistRepository>();
        services.AddHostedService<DraftOrderCleanupService>();
        services.AddHostedService<TokenBlacklistCleanupService>();
        services.AddHostedService<IdempotencyKeyCleanupService>();

        // Registrar IHttpContextAccessor para CurrentUserService
        services.AddHttpContextAccessor();

        // Registrar configuración de JWT
        services.Configure<JwtSettings>(configuration.GetSection("Jwt"));

        return services;
    }
}