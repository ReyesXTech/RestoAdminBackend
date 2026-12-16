using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

/// <summary>
/// Solicitud pública de alta de un restaurante (formulario de la web).
///
/// No crea nada por sí sola: es un lead. El propietario de la plataforma la
/// revisa y, si la aprueba, se crea el Tenant y se invita a su administrador.
/// Por eso NO es ITenantEntity: existe antes de que el restaurante exista.
/// </summary>
public class TenantRequest : BaseEntity
{
    public string RestaurantName { get; private set; } = string.Empty;
    public string ContactName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string? Message { get; private set; }

    public TenantRequestStatus Status { get; private set; } = TenantRequestStatus.Pending;
    public DateTime? ReviewedAtUtc { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public Guid? TenantId { get; private set; }
    public string? RejectionReason { get; private set; }

    private TenantRequest() { }

    public TenantRequest(string restaurantName, string contactName, string email, string phone, string? message)
    {
        RestaurantName = Require(restaurantName, nameof(restaurantName), 200);
        ContactName = Require(contactName, nameof(contactName), 200);
        Email = User.NormalizeEmail(email);
        Phone = Require(phone, nameof(phone), 20);

        if (!string.IsNullOrWhiteSpace(message))
        {
            var trimmed = message.Trim();
            Message = trimmed.Length > 1000 ? trimmed[..1000] : trimmed;
        }
    }

    public void Approve(Guid tenantId, Guid byUserId)
    {
        if (Status != TenantRequestStatus.Pending)
            throw new DomainValidationException(nameof(Status), "La solicitud ya fue revisada.");

        Status = TenantRequestStatus.Approved;
        TenantId = tenantId;
        ReviewedAtUtc = DateTime.UtcNow;
        ReviewedByUserId = byUserId;
        MarkAsUpdated();
    }

    public void Reject(string? reason, Guid byUserId)
    {
        if (Status != TenantRequestStatus.Pending)
            throw new DomainValidationException(nameof(Status), "La solicitud ya fue revisada.");

        Status = TenantRequestStatus.Rejected;
        ReviewedAtUtc = DateTime.UtcNow;
        ReviewedByUserId = byUserId;
        RejectionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        MarkAsUpdated();
    }

    private static string Require(string value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainValidationException(field, "Este campo es requerido.");

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new DomainValidationException(field, $"No puede exceder {maxLength} caracteres.");

        return trimmed;
    }
}
