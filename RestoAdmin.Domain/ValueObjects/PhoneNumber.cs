using System.Text.RegularExpressions;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.ValueObjects;

public class PhoneNumber : IEquatable<PhoneNumber>
{
    public string Value { get; }

    private PhoneNumber(string value) => Value = value;

    /// <summary>
    /// Cleans separators and validates basic E.164 format
    /// </summary>
    /// <param name="number"></param>
    /// <returns></returns>
    /// <exception cref="DomainValidationException"></exception>
    public static PhoneNumber Create(string number)
    {
        if (string.IsNullOrWhiteSpace(number))
            throw new DomainValidationException(nameof(number), "El teléfono no puede estar vacío.");

        var clean = Regex.Replace(number, @"[\s\-\.\(\)]", "");

        if (!Regex.IsMatch(clean, @"^\+?\d{7,15}$"))
            throw new DomainValidationException(nameof(number), "Formato de teléfono inválido.");

        return new PhoneNumber(clean);
    }

    public bool Equals(PhoneNumber? other) => other is not null && Value == other.Value;
    public override bool Equals(object? obj) => Equals(obj as PhoneNumber);
    public override int GetHashCode() => Value.GetHashCode(StringComparison.Ordinal);
    public override string ToString() => Value;
}