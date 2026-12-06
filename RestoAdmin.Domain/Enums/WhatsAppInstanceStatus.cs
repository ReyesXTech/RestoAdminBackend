namespace RestoAdmin.Domain.Enums;

/// <summary>
/// Estado de una instancia de WhatsApp (una por restaurante).
/// Los nombres coinciden con los que usa Evolution API para que n8n no tenga
/// que traducirlos.
/// </summary>
public enum WhatsAppInstanceStatus
{
    Creating = 1,
    Qr = 2,
    Connected = 3,
    Disconnected = 4,
    Banned = 5
}
