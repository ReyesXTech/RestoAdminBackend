using System.Security.Cryptography;
using System.Text;

namespace RestoAdmin.Application.Common.Security;

/// <summary>
/// Tokens de un solo uso para enlaces de correo (reset de contraseña, invitaciones).
///
/// El valor que viaja en el correo se genera con 32 bytes aleatorios (64 hex).
/// En la base de datos solo se guarda su SHA-256: si se filtra la BD, los enlaces
/// no se pueden reconstruir.
/// </summary>
public static class PasswordToken
{
    public static string Create()
        => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

    public static string Hash(string rawToken)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();
}
