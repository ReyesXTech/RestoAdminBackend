using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RestoAdmin.Application.Abstractions.Interfaces;
using StackExchange.Redis;

namespace RestoAdmin.Infrastructure.Evolution;

public sealed class RedisOptions
{
    public const string SectionName = "Redis";
    public string ConnectionString { get; set; } = "redis:6379";
}

/// <summary>
/// Borra de Redis las claves que Evolution deja cuando se elimina una instancia:
/// el hash de autenticación (creds, pre-keys, sesiones) y los marcadores que
/// Baileys guarda con el id de la instancia.
/// </summary>
public sealed class EvolutionCacheCleaner : IEvolutionCacheCleaner
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<EvolutionCacheCleaner> _logger;

    public EvolutionCacheCleaner(IConnectionMultiplexer redis, ILogger<EvolutionCacheCleaner> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task CleanupInstanceAsync(string? instanceId, string instanceName, CancellationToken ct = default)
    {
        try
        {
            var db = _redis.GetDatabase();

            await db.KeyDeleteAsync($"evolution:instance:{instanceName}");

            if (string.IsNullOrWhiteSpace(instanceId))
                return;

            // El hash de autenticación de la instancia.
            await db.KeyDeleteAsync($"evolution:instance:{instanceId}");

            // Marcadores de Baileys: evolution:baileys:{instanceId}_*
            var pattern = $"evolution:baileys:{instanceId}*";
            foreach (var endpoint in _redis.GetEndPoints())
            {
                var server = _redis.GetServer(endpoint);
                if (!server.IsConnected)
                    continue;

                await foreach (var key in server.KeysAsync(database: db.Database, pattern: pattern, pageSize: 500)
                                   .WithCancellation(ct))
                {
                    await db.KeyDeleteAsync(key);
                }
            }
        }
        catch (Exception ex)
        {
            // La limpieza de la caché no debe tumbar la desconexión.
            _logger.LogWarning(
                ex, "No se pudieron limpiar las claves de Redis de la instancia {Instance}.", instanceName);
        }
    }
}
