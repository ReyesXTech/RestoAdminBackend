using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RestoAdmin.Application.Abstractions.Interfaces;

namespace RestoAdmin.Infrastructure.Notifications;

public sealed class N8nOptions
{
    public const string SectionName = "N8n";
    public string? OrderReadyWebhookUrl { get; set; }
    public string? OrderReadyWebhookSecret { get; set; }
}

/// <summary>
/// Dispara el aviso de "pedido listo" al webhook de n8n. n8n resuelve la
/// instancia por tenant y envía el WhatsApp. Un fallo aquí no debe deshacer
/// el cambio de estado del pedido: el handler lo registra y sigue.
/// </summary>
public sealed class N8nOrderReadyNotifier : IOrderReadyNotifier
{
    private readonly HttpClient _httpClient;
    private readonly N8nOptions _options;
    private readonly ILogger<N8nOrderReadyNotifier> _logger;

    public N8nOrderReadyNotifier(
        HttpClient httpClient,
        IOptions<N8nOptions> options,
        ILogger<N8nOrderReadyNotifier> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task NotifyAsync(OrderReadyNotification notification, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_options.OrderReadyWebhookUrl))
        {
            _logger.LogWarning("N8n:OrderReadyWebhookUrl no está configurado; no se envía el aviso del pedido {OrderId}.", notification.OrderId);
            return;
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, _options.OrderReadyWebhookUrl)
            {
                Content = JsonContent.Create(notification)
            };

            if (!string.IsNullOrWhiteSpace(_options.OrderReadyWebhookSecret))
                request.Headers.Add("X-Webhook-Secret", _options.OrderReadyWebhookSecret);

            using var response = await _httpClient.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo enviar el aviso de pedido listo {OrderId} a n8n.", notification.OrderId);
            throw;
        }
    }
}
