namespace RestoAdmin.Application.Common.Models;

/// <summary>
/// Política de seguridad de las cuentas.
///
/// El bloqueo por intentos fallidos es por USUARIO (no por IP): un atacante que
/// rote IPs sigue topando con la misma cuenta. El límite por IP del rate limiter
/// es la primera barrera; este es el segunda.
/// </summary>
public class SecuritySettings
{
    public const string SectionName = "Security";

    public int MaxLoginAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
}
