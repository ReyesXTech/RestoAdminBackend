using RestoAdmin.Domain.Common;

namespace RestoAdmin.Domain.Entities;

/// <summary>
/// Refresh token de una sesión. Se guarda HASHEADO (SHA-256), nunca en claro.
///
/// Es rotativo: cada refresco revoca el anterior y emite uno nuevo. Si llega un
/// token ya revocado, se interpreta como posible robo y se revocan todos los del
/// usuario. Caduca a los 7 días (configurable).
/// </summary>
public class RefreshToken : BaseEntity
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }
    public string? CreatedByIp { get; private set; }

    private RefreshToken() { }

    public RefreshToken(Guid userId, string tokenHash, DateTime expiresAtUtc, string? createdByIp = null)
    {
        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
        CreatedByIp = createdByIp;
    }

    public bool IsActive => RevokedAtUtc is null && ExpiresAtUtc > DateTime.UtcNow;

    public void Revoke()
    {
        RevokedAtUtc = DateTime.UtcNow;
        MarkAsUpdated();
    }
}
