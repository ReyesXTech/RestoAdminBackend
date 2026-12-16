using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Application.Common.Security;
using RestoAdmin.Infrastructure.Persistence;
using RestoAdmin.Infrastructure.Persistence.Interceptors;
using RestoAdmin.Infrastructure.Notifications;
using RestoAdmin.Infrastructure.Evolution;
using RestoAdmin.Infrastructure.Repositories;
using RestoAdmin.Infrastructure.Services;
using RestoAdmin.Infrastructure.Services.Email;

namespace RestoAdmin.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── Tenant ────────────────────────────────────────────────────────────
        // Un solo TenantContext scoped por request. ITenantProvider (lectura) e
        // ITenantScope (escritura) apuntan a la MISMA instancia: si fueran dos
        // objetos distintos, el middleware escribiría en uno y el DbContext leería otro.
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantProvider>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<ITenantScope>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<TenantStampInterceptor>();
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<ITenantApiKeyRepository, TenantApiKeyRepository>();

        // Registrar DbContext con PostgreSQL
        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorCodesToAdd: null);
            });

            // El interceptor se resuelve del scope: necesita el tenant del request.
            options.AddInterceptors(sp.GetRequiredService<TenantStampInterceptor>());

            // Opcional: logging de queries en desarrollo
            #if DEBUG
            options.EnableSensitiveDataLogging();
            options.EnableDetailedErrors();
            #endif
        });

        // Registrar repositorios
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderStatusHistoryRepository, OrderStatusHistoryRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICurrentExchangeRateRepository, CurrentExchangeRateRepository>();

        // Registrar servicios de infraestructura
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IDateTimeProvider, DateTimeProvider>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<ITokenBlacklistRepository, TokenBlacklistRepository>();
        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
        services.AddScoped<ITenantInvitationRepository, TenantInvitationRepository>();
        services.AddScoped<IAuthAuditLogRepository, AuthAuditLogRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ITenantRequestRepository, TenantRequestRepository>();
        services.AddScoped<IRequestContext, HttpRequestContext>();
        services.AddScoped<PlatformOwnerGuard>();

        // Email: SMTP real (Mailpit en desarrollo, Brevo/Resend en producción)
        // o un no-op que solo registra en el log si no hay proveedor.
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        var emailProvider = configuration[$"{EmailOptions.SectionName}:Provider"] ?? "none";
        if (string.Equals(emailProvider, "smtp", StringComparison.OrdinalIgnoreCase))
            services.AddScoped<IEmailService, SmtpEmailService>();
        else
            services.AddScoped<IEmailService, NoopEmailService>();

        // Aviso de pedido listo: el backend dispara un webhook de n8n, que
        // resuelve la instancia del tenant y envía el WhatsApp.
        services.Configure<N8nOptions>(configuration.GetSection(N8nOptions.SectionName));
        services.AddHttpClient<IOrderReadyNotifier, N8nOrderReadyNotifier>();

        // Panel de WhatsApp: cliente mínimo para crear/conectar instancias.
        services.Configure<EvolutionOptions>(configuration.GetSection(EvolutionOptions.SectionName));
        services.AddHttpClient<IEvolutionClient, EvolutionClient>(client =>
            // Evolution puede tardar 8-50 s en devolver el primer QR (crear socket
            // + versión de WhatsApp Web). nginx espera hasta 240 s.
            client.Timeout = TimeSpan.FromSeconds(90));

        // Limpieza de las claves de Redis que Evolution deja al eliminar instancias.
        services.Configure<RedisOptions>(configuration.GetSection(RedisOptions.SectionName));
        var redisConnectionString = configuration[$"{RedisOptions.SectionName}:ConnectionString"] ?? "redis:6379";
        services.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(_ =>
        {
            var options = StackExchange.Redis.ConfigurationOptions.Parse(redisConnectionString);
            options.AbortOnConnectFail = false;
            return StackExchange.Redis.ConnectionMultiplexer.Connect(options);
        });
        services.AddScoped<IEvolutionCacheCleaner, EvolutionCacheCleaner>();

        services.AddHostedService<TokenBlacklistCleanupService>();
        services.AddHostedService<IdempotencyKeyCleanupService>();
        services.AddHostedService<WhatsAppSessionJanitor>();

        // Registrar IHttpContextAccessor para CurrentUserService
        services.AddHttpContextAccessor();

        // Registrar configuración de JWT
        services.Configure<JwtSettings>(configuration.GetSection("Jwt"));

        // Copia singleton para que los handlers (login/refresh) puedan leer la
        // caducidad sin depender de Microsoft.Extensions.Options en Application.
        var jwtSection = configuration.GetSection("Jwt");
        services.AddSingleton(new JwtSettings
        {
            SecretKey = jwtSection["SecretKey"] ?? string.Empty,
            Issuer = jwtSection["Issuer"] ?? "RestoAdmin",
            Audience = jwtSection["Audience"] ?? "RestoAdminClients",
            ExpirationMinutes = int.TryParse(jwtSection["ExpirationMinutes"], out var minutes) ? minutes : 60,
            RefreshTokenExpirationDays = int.TryParse(jwtSection["RefreshTokenExpirationDays"], out var days) ? days : 7
        });

        // Dueño de la plataforma (recibe y aprueba solicitudes de alta).
        services.AddSingleton(new PlatformSettings
        {
            OwnerEmail = configuration[$"{PlatformSettings.SectionName}:OwnerEmail"] ?? string.Empty
        });

        // Política de bloqueo por intentos fallidos.
        var security = configuration.GetSection(SecuritySettings.SectionName);
        services.AddSingleton(new SecuritySettings
        {
            MaxLoginAttempts = int.TryParse(security["MaxLoginAttempts"], out var maxAttempts) ? maxAttempts : 5,
            LockoutMinutes = int.TryParse(security["LockoutMinutes"], out var lockoutMinutes) ? lockoutMinutes : 15
        });

        // URL pública del frontend (enlaces de correos). Singleton simple para no
        // meter Microsoft.Extensions.Options en la capa de aplicación.
        services.AddSingleton(new FrontendSettings
        {
            BaseUrl = configuration[$"{FrontendSettings.SectionName}:BaseUrl"] ?? "http://localhost:4200"
        });

        return services;
    }
}
