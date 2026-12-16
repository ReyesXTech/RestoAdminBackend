namespace RestoAdmin.Application.Common.Models;

/// <summary>
/// Configuración de la plataforma (no de un restaurante).
/// OwnerEmail identifica al dueño del SaaS: es quien recibe y aprueba las
/// solicitudes de alta.
/// </summary>
public class PlatformSettings
{
    public const string SectionName = "Platform";

    public string OwnerEmail { get; set; } = string.Empty;
}
