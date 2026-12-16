using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Domain.Entities;

/// <summary>
/// Invitación para que una persona cree su propia cuenta en un restaurante.
///
/// El dueño/admin invita con nombre, email, teléfono y rol; la persona recibe un
/// correo, pone SU contraseña y la cuenta queda creada. Nunca se maneja una
/// contraseña ajena.
///
/// El token viaja en el correo y en la BD solo se guarda su SHA-256, igual que
/// en la recuperación de contraseña. Caduca a los 7 días.
///
/// No implementa ITenantEntity: la aceptación ocurre sin sesión, antes de saber
/// el restaurante. Tiene TenantId como columna y la FK a Tenant.
/// </summary>
public class TenantInvitation : BaseEntity
{
    public Guid TenantId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? AcceptedAtUtc { get; private set; }
    public Guid? InvitedByUserId { get; private set; }

    private TenantInvitation() { }

    public TenantInvitation(
        Guid tenantId,
        string email,
        string fullName,
        string phone,
        UserRole role,
        string tokenHash,
        DateTime expiresAtUtc,
        Guid? invitedByUserId = null)
    {
        TenantId = tenantId;
        Email = User.NormalizeEmail(email);
        FullName = string.IsNullOrWhiteSpace(fullName) ? throw new ArgumentException("El nombre es requerido.", nameof(fullName)) : fullName.Trim();
        Phone = phone?.Trim() ?? string.Empty;
        Role = role;
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
        InvitedByUserId = invitedByUserId;
    }

    public bool IsValid => AcceptedAtUtc is null && ExpiresAtUtc > DateTime.UtcNow;

    public void MarkAccepted()
    {
        AcceptedAtUtc = DateTime.UtcNow;
        MarkAsUpdated();
    }
}
