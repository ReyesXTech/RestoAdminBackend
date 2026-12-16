namespace RestoAdmin.Domain.Enums;

/// <summary>
/// Vía por la que el restaurante se conecta a WhatsApp.
/// Market A (Cuba) → Qr (Evolution/Baileys). Market B (diáspora) → CloudApi.
/// Ver SaaS/06 - Análisis de viabilidad §1-2.
/// </summary>
public enum WhatsAppMode
{
    Qr = 1,
    CloudApi = 2
}
