using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Interfaces;

namespace RestoAdmin.Infrastructure.Services;

public class TokenBlacklistCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<TokenBlacklistCleanupService> _logger;
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(6);

    public TokenBlacklistCleanupService(IServiceProvider serviceProvider, ILogger<TokenBlacklistCleanupService> logger)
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
                var repo = scope.ServiceProvider.GetRequiredService<ITokenBlacklistRepository>();
                await repo.CleanupExpiredAsync(stoppingToken);
                _logger.LogInformation("Limpieza de tokens revocados expirados completada.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error durante la limpieza de tokens revocados.");
            }

            await Task.Delay(_cleanupInterval, stoppingToken);
        }
    }
}