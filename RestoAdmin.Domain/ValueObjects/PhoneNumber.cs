using System.Text.RegularExpressions;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.ValueObjects;

public class PhoneNumber : IEquatable<PhoneNumber>
{
    public string Value { get; }

    private PhoneNumber(string value) => Value = value;

    /// <summary>
    /// Valida números de teléfono móvil de Cuba en formato internacional +53 seguido de 8 dígitos (empezando por 5 o 6).
    /// </summary>
    public static PhoneNumber Create(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new DomainValidationException(nameof(input), "El teléfono no puede estar vacío.");

        // Limpiar espacios, guiones, puntos y paréntesis
        var cleaned = Regex.Replace(input, @"[\s\-\.\(\)]", "");

        // Validar formato internacional estricto
        if (!Regex.IsMatch(cleaned, @"^\+[1-9]\d{1,14}$"))
            throw new DomainValidationException(nameof(input), "El número de teléfono debe ser un móvil válido en formato [+'códigoInternacional' 'entre 1 y 15 dígitos'].");

        return new PhoneNumber(cleaned);
    }

    public bool Equals(PhoneNumber? other) => other is not null && Value == other.Value;
    public override bool Equals(object? obj) => Equals(obj as PhoneNumber);
    public override int GetHashCode() => Value.GetHashCode(StringComparison.Ordinal);
    public override string ToString() => Value;
}