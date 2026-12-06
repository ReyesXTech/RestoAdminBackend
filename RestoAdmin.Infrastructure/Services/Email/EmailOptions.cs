namespace RestoAdmin.Infrastructure.Services.Email;

/// <summary>
/// Configuración de correo (sección "Email" de appsettings o variables Email__*).
///
/// Desarrollo: Provider=smtp, SmtpHost=mailpit, SmtpPort=1025, UseStartTls=false.
/// Producción: los datos SMTP del proveedor (Brevo, Resend, ...) y UseStartTls=true.
/// Provider=none desactiva el envío real (solo se registra en el log).
/// </summary>
public class EmailOptions
{
    public const string SectionName = "Email";

    public string Provider { get; set; } = "none";
    public string SmtpHost { get; set; } = "localhost";
    public int SmtpPort { get; set; } = 1025;
    public string? SmtpUser { get; set; }
    public string? SmtpPassword { get; set; }
    public string From { get; set; } = "no-reply@restoadmin.local";
    public string FromName { get; set; } = "RestoAdmin";
    public bool UseStartTls { get; set; }

    /// <summary>URL pública del frontend, para armar los enlaces de los correos.</summary>
    public string FrontendBaseUrl { get; set; } = "http://localhost:4200";
}
