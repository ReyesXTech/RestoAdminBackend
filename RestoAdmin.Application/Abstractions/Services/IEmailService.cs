namespace RestoAdmin.Application.Abstractions.Services;

/// <summary>
/// Mensaje de correo saliente. Se mantiene mínimo a propósito: el HTML se
/// construye en el caso de uso, no aquí.
/// </summary>
public record EmailMessage(string To, string Subject, string HtmlBody, string? TextBody = null);

/// <summary>
/// Envío de correo. La implementación real es SMTP (sirve tanto para Mailpit
/// en desarrollo como para Brevo/Resend en producción, solo cambia la config).
/// </summary>
public interface IEmailService
{
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
}
