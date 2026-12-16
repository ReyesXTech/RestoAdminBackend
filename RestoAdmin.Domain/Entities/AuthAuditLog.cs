using RestoAdmin.Domain.Common;

namespace RestoAdmin.Domain.Entities;

/// <summary>
/// Registro de eventos de autenticación (quién intentó entrar, cuándo, desde dónde).
///
/// No guarda contraseñas ni tokens: solo el hecho, el email, el resultado y los
/// datos de la petición. Es la base para detectar fuerza bruta y para saber qué
/// pasó cuando un cliente dice "no puedo entrar".
/// </summary>
public class AuthAuditLog : BaseEntity
{
    /// <summary>Restaurante del intento, cuando se conoce (null en fallos sin usuario).</summary>
    public Guid? TenantId { get; private set; }
    public Guid? UserId { get; private set; }
    public string? Email { get; private set; }
    public string EventName { get; private set; } = string.Empty;
    public bool Success { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }

    private AuthAuditLog() { }

    public AuthAuditLog(
        string eventName,
        bool success,
        Guid? tenantId = null,
        string? email = null,
        Guid? userId = null,
        string? ipAddress = null,
        string? userAgent = null)
    {
        EventName = eventName;
        Success = success;
        TenantId = tenantId;
        Email = email;
        UserId = userId;
        IpAddress = ipAddress;
        UserAgent = userAgent;
    }
}

/// <summary>Nombres de eventos de auditoría (estables, para consultar).</summary>
public static class AuthAuditEvents
{
    public const string Login = "login";
    public const string LoginFailed = "login_failed";
    public const string ForgotPassword = "forgot_password";
    public const string PasswordReset = "password_reset";
    public const string InvitationAccepted = "invitation_accepted";
    public const string InvitationCreated = "invitation_created";
}
