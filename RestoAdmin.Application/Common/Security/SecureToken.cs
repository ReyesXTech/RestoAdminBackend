using System.Security.Cryptography;
using System.Text;

namespace RestoAdmin.Application.Common.Security;

/// <summary>
/// Tokens opacos aleatorios (refresh token, etc.).
/// El valor viaja al cliente; en la BD solo se guarda su SHA-256.
/// </summary>
public static class SecureToken
{
    public static string Create()
        => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

    public static string Hash(string rawToken)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();
}
