namespace RestoAdmin.Application.Common.Models;

/// <summary>
/// URL pública del frontend, para armar los enlaces de los correos
/// (recuperación de contraseña, invitaciones). Se configura con Frontend__BaseUrl.
/// </summary>
public class FrontendSettings
{
    public const string SectionName = "Frontend";

    public string BaseUrl { get; set; } = "http://localhost:4200";
}
