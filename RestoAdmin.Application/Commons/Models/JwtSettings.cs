namespace RestoAdmin.Application.Common.Models;

public class JwtSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 60;

    /// <summary>Días que vive el refresh token (cookie httpOnly, rotativa).</summary>
    public int RefreshTokenExpirationDays { get; set; } = 7;
}