using RestoAdmin.Domain.Common;

namespace RestoAdmin.Domain.Entities;

/// <summary>
/// Token para restablecer la contraseña.
///
/// El valor que viaja en el correo NUNCA se guarda: se guarda su hash SHA-256.
/// Así, si alguien lee la base de datos, no puede usar los enlaces.
/// Es de un solo uso y caduca (1 hora).
///
/// No implementa ITenantEntity: el flujo ocurre antes de saber el restaurante.
/// </summary>
public class PasswordResetToken : BaseEntity
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? UsedAtUtc { get; private set; }

    private PasswordResetToken() { }

    public PasswordResetToken(Guid userId, string tokenHash, DateTime expiresAtUtc)
    {
        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
    }

    public bool IsValid => UsedAtUtc is null && ExpiresAtUtc > DateTime.UtcNow;

    public void MarkUsed()
    {
        UsedAtUtc = DateTime.UtcNow;
        MarkAsUpdated();
    }
}
