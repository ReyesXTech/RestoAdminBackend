using PhoneNumbers; // libphonenumber-csharp
using RestoAdmin.Domain.Exceptions;
using System.Text.RegularExpressions;

namespace RestoAdmin.Domain.ValueObjects;

public class PhoneNumber : IEquatable<PhoneNumber>
{
    public string Value { get; } // Formato E.164: "+5351234567"

    private PhoneNumber(string value)
    {
        Value = value;
    }

    /// <summary>
    /// Crea un PhoneNumber a partir de cualquier string de entrada (con o sin código de país, espacios, etc.).
    /// </summary>
    public static PhoneNumber Create(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new DomainValidationException(nameof(input), "El teléfono no puede estar vacío.");

        var phoneUtil = PhoneNumberUtil.GetInstance();
        try
        {
            // 'CU' como región por defecto si no viene código de país
            var parsed = phoneUtil.Parse(input, "CU");

            // Verificación personalizada para Cuba debido a prefijos faltantes en la metadata
            if (parsed.CountryCode == 53) // Cuba
            {
                if (!IsValidCubanMobile(parsed))
                    throw new DomainValidationException(nameof(input), "El número de teléfono no es válido. Solo se aceptan móviles cubanos (prefijo 5 o 6, 8 dígitos).");
            }
            else
            {
                // Para otros países confiamos en la validación estándar
                if (!phoneUtil.IsValidNumber(parsed))
                    throw new DomainValidationException(nameof(input), "El número de teléfono no es válido.");
            }

            string e164 = phoneUtil.Format(parsed, PhoneNumberFormat.E164);
            return new PhoneNumber(e164);
        }
        catch (NumberParseException ex)
        {
            throw new DomainValidationException(nameof(input), $"No se pudo interpretar el número: {ex.Message}");
        }
    }

    /// <summary>
    /// Valida que el número cubano sea un móvil con 8 dígitos que empiece por 5 o 6.
    /// </summary>
    private static bool IsValidCubanMobile(PhoneNumbers.PhoneNumber parsed)
    {
        // Número significativo nacional (sin código de país ni extensión)
        string national = parsed.NationalNumber.ToString();

        // Debe tener exactamente 8 dígitos y empezar con 5 o 6
        return Regex.IsMatch(national, @"^[56]\d{7}$");
    }

    public bool Equals(PhoneNumber? other) => other is not null && Value == other.Value;
    public override bool Equals(object? obj) => Equals(obj as PhoneNumber);
    public override int GetHashCode() => Value.GetHashCode(StringComparison.Ordinal);
    public override string ToString() => Value;

    public string CountryCode
    {
        get
        {
            var parsed = PhoneNumberUtil.GetInstance().Parse(Value, null);
            return "+" + parsed.CountryCode;
        }
    }

    public string NationalNumber
    {
        get
        {
            var parsed = PhoneNumberUtil.GetInstance().Parse(Value, null);
            return parsed.NationalNumber.ToString();
        }
    }

    public string ToDisplayString()
    {
        var phoneUtil = PhoneNumberUtil.GetInstance();
        var parsed = phoneUtil.Parse(Value, null);
        return phoneUtil.Format(parsed, PhoneNumberFormat.INTERNATIONAL);
    }

    public static string FormatForDisplay(string e164)
    {
        if (string.IsNullOrEmpty(e164)) return e164;
        var phoneUtil = PhoneNumberUtil.GetInstance();
        try
        {
            var parsed = phoneUtil.Parse(e164, null);
            return phoneUtil.Format(parsed, PhoneNumberFormat.INTERNATIONAL);
        }
        catch
        {
            return e164;
        }
    }
}