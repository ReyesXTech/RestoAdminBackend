using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Services;

public class IdempotencyKeyCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<IdempotencyKeyCleanupService> _logger;
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(6);

    public IdempotencyKeyCleanupService(IServiceProvider serviceProvider, ILogger<IdempotencyKeyCleanupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                // IgnoreQueryFilters: este job no corre dentro de un request, así que
                // no hay tenant. Sin esto, el filtro global no devolvería nada y la
                // limpieza sería un no-op silencioso.
                var expired = context.IdempotencyKeys
                    .IgnoreQueryFilters()
                    .Where(k => k.ExpiresAtUtc < DateTime.UtcNow);
                context.IdempotencyKeys.RemoveRange(expired);
                await context.SaveChangesAsync(stoppingToken);
                _logger.LogInformation("Cleaned up expired idempotency keys.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during idempotency key cleanup.");
            }
            await Task.Delay(_cleanupInterval, stoppingToken);
        }
    }
}
