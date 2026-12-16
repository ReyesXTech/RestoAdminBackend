using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RestoAdmin.Application.Abstractions.Interfaces;

namespace RestoAdmin.Infrastructure.Evolution;

public sealed class EvolutionOptions
{
    public const string SectionName = "Evolution";
    public string BaseUrl { get; set; } = "http://evolution:8080";
    public string ApiKey { get; set; } = string.Empty;
    public string WebhookUrl { get; set; } = "http://n8n:5678/webhook/1234";
}

/// <summary>
/// Cliente mínimo de Evolution API para el panel de WhatsApp.
/// El backend no envía mensajes de negocio por aquí; el bot sigue en n8n.
/// </summary>
public sealed class EvolutionClient : IEvolutionClient
{
    private readonly HttpClient _http;
    private readonly EvolutionOptions _options;
    private readonly ILogger<EvolutionClient> _logger;

    public EvolutionClient(
        HttpClient http,
        IOptions<EvolutionOptions> options,
        ILogger<EvolutionClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;

        _http.BaseAddress = new Uri(_options.BaseUrl.TrimEnd('/') + "/");
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
            _http.DefaultRequestHeaders.Add("apikey", _options.ApiKey);
    }

    public async Task<EvolutionQr?> CreateAsync(string instanceName, CancellationToken ct = default)
    {
        EvolutionQr? qr = null;

        try
        {
            var create = await _http.PostAsJsonAsync("instance/create", new
            {
                instanceName,
                qrcode = true,
                integration = "WHATSAPP-BAILEYS"
            }, ct);

            if (create.IsSuccessStatusCode)
            {
                try
                {
                    using var doc = JsonDocument.Parse(await create.Content.ReadAsStringAsync(ct));
                    if (doc.RootElement.TryGetProperty("qrcode", out var qrcode) &&
                        qrcode.ValueKind == JsonValueKind.Object)
                    {
                        var base64 = ReadString(qrcode, "base64");
                        if (!string.IsNullOrWhiteSpace(base64))
                        {
                            qr = new EvolutionQr(
                                instanceName,
                                base64,
                                ReadString(qrcode, "code"),
                                ReadString(qrcode, "pairingCode"));
                        }
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "No se pudo leer el QR de la respuesta de create para {Instance}.", instanceName);
                }
            }
            else if (create.StatusCode != HttpStatusCode.Conflict)
            {
                _logger.LogWarning(
                    "Evolution create para {Instance} devolvió {Status}.", instanceName, (int)create.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo crear la instancia {Instance}.", instanceName);
            throw;
        }

        await ConfigureWebhookAsync(instanceName, ct);
        return qr;
    }

    public async Task<EvolutionQr> ConnectAsync(string instanceName, CancellationToken ct = default)
    {
        using var response = await _http.GetAsync($"instance/connect/{Uri.EscapeDataString(instanceName)}", ct);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var root = doc.RootElement;

        return new EvolutionQr(
            instanceName,
            ReadString(root, "base64"),
            ReadString(root, "code"),
            ReadString(root, "pairingCode")
        );
    }

    public async Task<EvolutionInstanceState?> TryGetStateAsync(string instanceName, CancellationToken ct = default)
    {
        using var response = await _http.GetAsync($"instance/connectionState/{Uri.EscapeDataString(instanceName)}", ct);

        // 404 = la instancia no existe todavía. No es un error: es "sin conectar".
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var instance = doc.RootElement.TryGetProperty("instance", out var i) ? i : doc.RootElement;

        var phone = ReadString(instance, "ownerJid")?.Split('@')[0]
            ?? await GetPhoneFromListAsync(instanceName, ct);

        return new EvolutionInstanceState(
            instanceName,
            ReadString(instance, "state") ?? "unknown",
            phone
        );
    }

    private async Task<string?> GetPhoneFromListAsync(string instanceName, CancellationToken ct)
    {
        try
        {
            using var response = await _http.GetAsync("instance/fetchInstances", ct);
            if (!response.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;

            foreach (var item in doc.RootElement.EnumerateArray())
            {
                if (!string.Equals(ReadString(item, "name"), instanceName, StringComparison.OrdinalIgnoreCase))
                    continue;

                return ReadString(item, "ownerJid")?.Split('@')[0]
                    ?? ReadString(item, "number");
            }
        }
        catch
        {
            // El teléfono es informativo; no debe tumbar el estado.
        }

        return null;
    }

    public async Task RestartAsync(string instanceName, CancellationToken ct = default)
    {
        using var response = await _http.PostAsync($"instance/restart/{Uri.EscapeDataString(instanceName)}", null, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<bool> LogoutAsync(string instanceName, CancellationToken ct = default)
    {
        using var response = await _http.DeleteAsync($"instance/logout/{Uri.EscapeDataString(instanceName)}", ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return false;

        response.EnsureSuccessStatusCode();
        return true;
    }

    public async Task<string?> GetInstanceIdAsync(string instanceName, CancellationToken ct = default)
    {
        try
        {
            using var response = await _http.GetAsync("instance/fetchInstances", ct);
            if (!response.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;

            foreach (var item in doc.RootElement.EnumerateArray())
            {
                if (string.Equals(ReadString(item, "name"), instanceName, StringComparison.OrdinalIgnoreCase))
                    return ReadString(item, "id");
            }
        }
        catch (Exception ex)
        {
            _logger.LogInformation(ex, "No se pudo obtener el id de la instancia {Instance}.", instanceName);
        }

        return null;
    }

    public async Task DeleteAsync(string instanceName, CancellationToken ct = default)
    {
        using var response = await _http.DeleteAsync($"instance/delete/{Uri.EscapeDataString(instanceName)}", ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return;

        response.EnsureSuccessStatusCode();
    }

    private async Task ConfigureWebhookAsync(string instanceName, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_options.WebhookUrl))
            return;

        try
        {
            var body = new
            {
                webhook = new
                {
                    url = _options.WebhookUrl,
                    events = new[] { "MESSAGES_UPSERT", "CONNECTION_UPDATE" },
                    enabled = true
                }
            };

            using var response = await _http.PostAsJsonAsync($"webhook/set/{Uri.EscapeDataString(instanceName)}", body, ct);
            if (!response.IsSuccessStatusCode)
                _logger.LogWarning("No se pudo configurar el webhook de {Instance}: {Status}.", instanceName, (int)response.StatusCode);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error configurando el webhook de {Instance}.", instanceName);
        }
    }

    private static string? ReadString(JsonElement element, string property)
        => element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
