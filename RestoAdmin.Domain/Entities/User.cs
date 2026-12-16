using System.Text.RegularExpressions;
using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

public class User : BaseEntity, ITenantEntity
{
    public const int MaxEmailLength = 320;

    private static readonly Regex EmailPattern = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public Guid TenantId { get; set; }
    public string FullName { get; private set; }
    public PhoneNumber Phone { get; private set; }
    public UserRole Role { get; private set; }
    public string PasswordHash { get; private set; } = string.Empty;

    /// <summary>
    /// Email de login. Único en TODO el sistema (no por tenant): es el identificador
    /// que permite entrar sin saber a qué restaurante perteneces.
    /// Es opcional en la entidad porque los usuarios históricos no tienen; las altas
    /// nuevas lo exigen desde la capa de aplicación.
    /// </summary>
    public string? Email { get; private set; }

    public DateTime? LastLoginUtc { get; private set; }
    public bool IsActive { get; private set; } = true;

    /// <summary>Intentos fallidos consecutivos (se reinicia al entrar bien).</summary>
    public int AccessFailedCount { get; private set; }

    /// <summary>Hasta cuándo está bloqueada la cuenta. Null = no bloqueada.</summary>
    public DateTime? LockoutEndUtc { get; private set; }

    public bool IsLockedOut => LockoutEndUtc is not null && LockoutEndUtc > DateTime.UtcNow;

    private User() { }

    public User(string fullName, UserRole role, string passwordHash, PhoneNumber phone, string? email = null)
    {
        FullName = fullName ?? throw new ArgumentNullException(nameof(fullName));
        Role = role;
        Phone = phone ?? throw new ArgumentNullException(nameof(phone));
        PasswordHash = passwordHash ?? throw new ArgumentNullException(nameof(passwordHash));

        if (string.IsNullOrWhiteSpace(FullName.Trim())) throw new DomainValidationException(nameof(fullName), "El nombre completo es requerido.");

        if (!string.IsNullOrWhiteSpace(email))
            Email = NormalizeEmail(email);
    }

    /// <summary>
    /// Normaliza y valida el email. Minúsculas y sin espacios, para que
    /// "Juan@X.com" y "juan@x.com" sean el mismo usuario.
    /// </summary>
    public static string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainValidationException(nameof(email), "El email es requerido.");

        var normalized = email.Trim().ToLowerInvariant();

        if (normalized.Length > MaxEmailLength)
            throw new DomainValidationException(nameof(email), $"El email no puede exceder {MaxEmailLength} caracteres.");

        if (!EmailPattern.IsMatch(normalized))
            throw new DomainValidationException(nameof(email), "El email no tiene un formato válido.");

        return normalized;
    }

    public void UpdateEmail(string? email)
    {
        Email = string.IsNullOrWhiteSpace(email) ? null : NormalizeEmail(email);
        MarkAsUpdated();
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

    public void RecordLogin()
    {
        LastLoginUtc = DateTime.UtcNow;
        AccessFailedCount = 0;
        LockoutEndUtc = null;
        MarkAsUpdated();
    }

    /// <summary>
    /// Suma un fallo y, al llegar al máximo, bloquea la cuenta temporalmente.
    /// El contador se reinicia al bloquear para que un bloqueo no se encadene.
    /// </summary>
    public void RegisterFailedLogin(int maxAttempts, TimeSpan lockoutDuration)
    {
        AccessFailedCount++;

        if (AccessFailedCount >= maxAttempts)
        {
            LockoutEndUtc = DateTime.UtcNow.Add(lockoutDuration);
            AccessFailedCount = 0;
        }

        MarkAsUpdated();
    }

    public void ResetFailedLogins()
    {
        if (AccessFailedCount == 0 && LockoutEndUtc is null) return;

        AccessFailedCount = 0;
        LockoutEndUtc = null;
        MarkAsUpdated();
    }

    public void Deactivate() { IsActive = false; MarkAsUpdated(); }
    public void Activate() { IsActive = true; MarkAsUpdated(); }

    /// <summary>Owner y Admin gestionan usuarios; Operador no.</summary>
    public bool CanManageUsers() => Role is UserRole.Owner or UserRole.Admin;
}