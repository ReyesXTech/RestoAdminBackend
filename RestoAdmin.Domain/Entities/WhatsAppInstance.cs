using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

/// <summary>
/// Instancia de WhatsApp de un restaurante. Es el puente entre el mundo del bot
/// (Evolution manda el nombre de la instancia en cada webhook) y el mundo del
/// backend (que trabaja con TenantId).
///
/// Por qué existe ya, aunque la fase 2 es la que gestiona el QR: el workflow de
/// n8n necesita una tabla para resolver "instancia → restaurante" y poder filtrar
/// el menú por tenant. Sin esto, el bot de un restaurante puede ofrecer los platos
/// de otro.
///
/// Se llama <c>InstanceName</c> y no <c>InstanceId</c> a propósito: Evolution
/// identifica la instancia por su nombre (el slug del restaurante), no por un GUID.
/// </summary>
public class WhatsAppInstance : BaseEntity, ITenantEntity
{
    public const int MaxInstanceNameLength = 60;
    public const int MaxPhoneLength = 20;

    public Guid TenantId { get; set; }

    /// <summary>Nombre de la instancia en Evolution. Único en todo el sistema.</summary>
    public string InstanceName { get; private set; } = null!;

    public WhatsAppInstanceStatus Status { get; private set; } = WhatsAppInstanceStatus.Creating;

    /// <summary>Número de WhatsApp conectado, si ya se escaneó el QR.</summary>
    public string? PhoneNumber { get; private set; }

    private WhatsAppInstance() { } // EF Core

    public WhatsAppInstance(string instanceName)
    {
        InstanceName = NormalizeInstanceName(instanceName);
        Status = WhatsAppInstanceStatus.Creating;
    }

    public void MarkConnected(string? phoneNumber = null)
    {
        Status = WhatsAppInstanceStatus.Connected;
        if (!string.IsNullOrWhiteSpace(phoneNumber))
            PhoneNumber = phoneNumber.Trim();
        MarkAsUpdated();
    }

    public void MarkDisconnected(bool forgetPhone = false)
    {
        Status = WhatsAppInstanceStatus.Disconnected;
        if (forgetPhone) PhoneNumber = null;
        MarkAsUpdated();
    }

    public void MarkQr()
    {
        Status = WhatsAppInstanceStatus.Qr;
        MarkAsUpdated();
    }

    /// <summary>
    /// Cambia el nombre de la instancia en Evolution. Se usa para rotar el nombre
    /// cuando la instancia anterior queda en un estado del que no se puede salir.
    /// </summary>
    public void Rename(string instanceName)
    {
        InstanceName = NormalizeInstanceName(instanceName);
        MarkAsUpdated();
    }

    public void MarkBanned()
    {
        Status = WhatsAppInstanceStatus.Banned;
        MarkAsUpdated();
    }

    /// <summary>
    /// Misma regla que el slug del restaurante: minúsculas, números y guiones.
    /// Así el nombre de la instancia coincide con el slug y se puede mapear a ojo.
    /// </summary>
    public static string NormalizeInstanceName(string instanceName)
    {
        if (string.IsNullOrWhiteSpace(instanceName))
            throw new DomainValidationException(nameof(instanceName), "El nombre de la instancia es requerido.");

        var normalized = instanceName.Trim().ToLowerInvariant();

        if (normalized.Length > MaxInstanceNameLength)
            throw new DomainValidationException(
                nameof(instanceName),
                $"El nombre de la instancia no puede exceder {MaxInstanceNameLength} caracteres.");

        return normalized;
    }
}
