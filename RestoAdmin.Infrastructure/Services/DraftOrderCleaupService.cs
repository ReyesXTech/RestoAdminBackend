using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Interfaces;

namespace RestoAdmin.Infrastructure.Services;

public class DraftOrderCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DraftOrderCleanupService> _logger;
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(6);
    private readonly TimeSpan _expirationThreshold = TimeSpan.FromHours(24);

    public DraftOrderCleanupService(IServiceProvider serviceProvider, ILogger<DraftOrderCleanupService> logger)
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
                var repo = scope.ServiceProvider.GetRequiredService<IDraftOrderRepository>();
                var olderThan = DateTime.UtcNow.Subtract(_expirationThreshold);
                var expired = await repo.GetExpiredAsync(olderThan, stoppingToken);

                foreach (var draft in expired)
                {
                    await repo.DeleteAsync(draft.Id, stoppingToken);
                }

                _logger.LogInformation("Cleanup completed. Deleted {Count} expired draft orders.", expired.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during draft order cleanup.");
            }

            await Task.Delay(_cleanupInterval, stoppingToken);
        }
    }
}