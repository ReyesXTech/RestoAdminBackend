using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

public class User : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public string FullName { get; private set; }
    public PhoneNumber Phone { get; private set; }
    public UserRole Role { get; private set; }
    public string PasswordHash { get; private set; } = string.Empty;

    public DateTime? LastLoginUtc { get; private set; }
    public bool IsActive { get; private set; } = true;

    private User() { }

    public User(string fullName, UserRole role, string passwordHash, PhoneNumber phone)
    {
        FullName = fullName ?? throw new ArgumentNullException(nameof(fullName));
        Role = role;
        Phone = phone ?? throw new ArgumentNullException(nameof(phone));
        PasswordHash = passwordHash ?? throw new ArgumentNullException(nameof(passwordHash));

        if (string.IsNullOrWhiteSpace(FullName.Trim())) throw new DomainValidationException(nameof(fullName), "El nombre completo es requerido.");
    }

    public void UpdateProfile(string newName, PhoneNumber newPhone)
    {
        if (!string.IsNullOrWhiteSpace(newName)) FullName = newName.Trim();
        Phone = newPhone;
        MarkAsUpdated();
    }

    public void UpdateRole(UserRole newRole) { 
        Role = newRole; 
        MarkAsUpdated(); 
    }

    public void UpdatePassword(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash)) throw new DomainValidationException(nameof(newPasswordHash), "El hash de contraseña no puede estar vacío.");
        PasswordHash = newPasswordHash;
        MarkAsUpdated();
    }

    public void RecordLogin() { LastLoginUtc = DateTime.UtcNow; MarkAsUpdated(); }
    public void Deactivate() { IsActive = false; MarkAsUpdated(); }
    public void Activate() { IsActive = true; MarkAsUpdated(); }

    /// <summary>Owner y Admin gestionan usuarios; Operador no.</summary>
    public bool CanManageUsers() => Role is UserRole.Owner or UserRole.Admin;
}