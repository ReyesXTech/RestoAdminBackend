using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Infrastructure.Persistence;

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
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var orderRepository = scope.ServiceProvider.GetRequiredService<IOrderRepository>();
                var olderThan = DateTime.UtcNow.Subtract(_expirationThreshold);

                // Obtener todos los borradores expirados (por fecha de creación)
                var candidateDrafts = await dbContext.DraftOrders
                    .Where(d => d.CreatedAtUtc < olderThan)
                    .ToListAsync(stoppingToken);

                var draftsToDelete = new List<Domain.Entities.DraftOrder>();

                foreach (var draft in candidateDrafts)
                {
                    if (draft.ConfirmedOrderId == null)
                    {
                        // Borrador no confirmado -> se puede eliminar
                        draftsToDelete.Add(draft);
                    }
                    else
                    {
                        // Borrador confirmado: verificar estado de la orden asociada
                        var order = await orderRepository.GetByIdAsync(draft.ConfirmedOrderId.Value, stoppingToken);
                        if (order == null || order.Status != OrderStatus.Pendiente)
                        {
                            // La orden no existe o ya no está pendiente -> el borrador ya no es modificable
                            draftsToDelete.Add(draft);
                        }
                        // Si la orden está Pendiente, el borrador se conserva
                    }
                }

                if (draftsToDelete.Any())
                {
                    dbContext.DraftOrders.RemoveRange(draftsToDelete);
                    await dbContext.SaveChangesAsync(stoppingToken);
                }

                _logger.LogInformation("DraftOrder cleanup completed. Deleted {Count} expired drafts.", draftsToDelete.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during draft order cleanup.");
            }

            await Task.Delay(_cleanupInterval, stoppingToken);
        }
    }
}