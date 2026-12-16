using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Services;

namespace RestoAdmin.Infrastructure.Services.Email;

/// <summary>
/// Implementación cuando no hay proveedor configurado (Email:Provider = none).
/// No envía nada, pero deja el contenido en el log para no perder los enlaces
/// durante el desarrollo.
/// </summary>
public class NoopEmailService : IEmailService
{
    private readonly ILogger<NoopEmailService> _logger;

    public NoopEmailService(ILogger<NoopEmailService> logger) => _logger = logger;

    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        _logger.LogWarning(
            "Email sin proveedor configurado. NO se envió a {To}: {Subject}. Contenido: {Body}",
            message.To, message.Subject, message.HtmlBody);
        return Task.CompletedTask;
    }
}
