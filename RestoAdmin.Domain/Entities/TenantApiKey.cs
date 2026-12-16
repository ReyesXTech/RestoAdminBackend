using System.Security.Cryptography;
using System.Text;
using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.Entities;

/// <summary>
/// API key de un restaurante, para que su bot (n8n) pueda hablar con el backend.
///
/// Antes había UNA sola clave global en el .env, así que el backend no podía saber
/// qué restaurante estaba llamando. Ahora cada tenant tiene la suya y la clave es
/// lo que resuelve el tenant.
///
/// La clave NUNCA se guarda en claro: se guarda su SHA-256. Si alguien se lleva la
/// base, no puede reconstruir las llaves. Guardar hashes (no cifrado) es correcto
/// aquí porque una API key es un secreto aleatorio de alta entropía: no se puede
/// "adivinar" como una contraseña, así que no hace falta un hash lento (bcrypt).
/// </summary>
public class TenantApiKey : BaseEntity, ITenantEntity
{
    public const int MaxNameLength = 100;
    public const int HashLength = 64;   // SHA-256 en hexadecimal
    public const int PrefixLength = 8;

    public Guid TenantId { get; set; }

    /// <summary>Nombre para que el humano la identifique ("Bot principal").</summary>
    public string Name { get; private set; } = null!;

    /// <summary>SHA-256 de la clave en hexadecimal. Es lo único que se guarda.</summary>
    public string KeyHash { get; private set; } = null!;

    /// <summary>
    /// Primeros caracteres de la clave, para poder identificarla en una lista sin
    /// revelarla entera (ej. "a3f9c1d2…").
    /// </summary>
    public string KeyPrefix { get; private set; } = null!;

    public bool IsActive { get; private set; } = true;

    /// <summary>Última vez que se usó. Nulo si nunca se usó.</summary>
    public DateTime? LastUsedAtUtc { get; private set; }

    public DateTime? RevokedAtUtc { get; private set; }

    private TenantApiKey() { } // EF Core

    public static TenantApiKey Create(string name, string plainTextKey)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainValidationException(nameof(name), "El nombre de la API key es requerido.");

        if (string.IsNullOrWhiteSpace(plainTextKey))
            throw new DomainValidationException(nameof(plainTextKey), "La API key es requerida.");

        var prefixLength = Math.Min(PrefixLength, plainTextKey.Length);
        var prefix = plainTextKey[..prefixLength] + "…";

        return new TenantApiKey
        {
            Name = name.Trim(),
            KeyHash = HashKey(plainTextKey),
            KeyPrefix = prefix,
            IsActive = true
        };
    }

    /// <summary>
    /// SHA-256 de la clave en hexadecimal mayúscula. Determinista: la misma clave
    /// siempre produce el mismo hash, y por eso se puede buscar por índice.
    /// </summary>
    public static string HashKey(string plainTextKey)
    {
        if (string.IsNullOrWhiteSpace(plainTextKey))
            throw new DomainValidationException(nameof(plainTextKey), "La API key es requerida.");

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainTextKey));
        return Convert.ToHexString(bytes);
    }

    public void MarkUsed(DateTime utcNow)
    {
        LastUsedAtUtc = utcNow;
    }

    public void Revoke(DateTime utcNow)
    {
        IsActive = false;
        RevokedAtUtc = utcNow;
        MarkAsUpdated();
    }
}
