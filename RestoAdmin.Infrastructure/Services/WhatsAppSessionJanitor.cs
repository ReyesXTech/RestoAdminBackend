using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Services;

/// <summary>
/// Cierra las sesiones de QR que quedaron abandonadas. Si una instancia se queda
/// en "connecting" sin que nadie escanee, Evolution la reconecta en bucle y crea
/// clientes nuevos cada pocos minutos; esos clientes zombis acaban bloqueando las
/// conexiones nuevas (el create/connect se queda colgado).
/// </summary>
public class WhatsAppSessionJanitor : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MaxWaiting = TimeSpan.FromMinutes(4);

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<WhatsAppSessionJanitor> _logger;

    public WhatsAppSessionJanitor(
        IServiceProvider serviceProvider,
        ILogger<WhatsAppSessionJanitor> logger)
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
                await CleanupAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error limpiando sesiones de WhatsApp abandonadas.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task CleanupAsync(CancellationToken ct)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var evolution = scope.ServiceProvider.GetRequiredService<IEvolutionClient>();

        var cutoff = DateTime.UtcNow - MaxWaiting;

        // El filtro global de tenant falla cerrado sin tenant resuelto.
        var stale = await db.WhatsAppInstances
            .IgnoreQueryFilters()
            .Where(i => i.Status == WhatsAppInstanceStatus.Qr &&
                        (i.UpdatedAtUtc == null || i.UpdatedAtUtc < cutoff))
            .ToListAsync(ct);

        foreach (var instance in stale)
        {
            try
            {
                var live = await evolution.TryGetStateAsync(instance.InstanceName, ct);

                if (live is not null &&
                    !string.Equals(live.State, "close", StringComparison.OrdinalIgnoreCase))
                {
                    await evolution.LogoutAsync(instance.InstanceName, ct);
                }
            }
            catch (Exception ex)
            {
                _logger.LogInformation(
                    ex, "No se pudo cerrar la sesión abandonada {Instance}.", instance.InstanceName);
            }

            instance.MarkDisconnected(forgetPhone: true);
            await db.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Sesión de WhatsApp abandonada cerrada: {Instance}.", instance.InstanceName);
        }
    }
}
