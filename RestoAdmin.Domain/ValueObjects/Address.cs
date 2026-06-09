using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.ValueObjects;

public class Address : IEquatable<Address>
{
    public string City { get; }
    public string Municipality { get; } 
    public string Street { get; }               // todo en un campo libre
    public string? AdditionalInfo { get; }

    private Address(string city, string municipality, string street, string? additionalInfo)
    {
        City = city.Trim();
        Municipality = municipality.Trim();
        Street = street.Trim();
        AdditionalInfo = additionalInfo?.Trim();
    }

    public static Address Create(
        string city,
        string municipality,
        string street,
        string? additionalInfo = null)
    {
        if (string.IsNullOrWhiteSpace(city))
            throw new DomainValidationException(nameof(city), "La ciudad es requerida.");
        if (string.IsNullOrWhiteSpace(municipality))
            throw new DomainValidationException(nameof(municipality), "El municipio es requerido.");
        if (string.IsNullOrWhiteSpace(street))
            throw new DomainValidationException(nameof(street), "La calle es requerida.");

        return new Address(city, municipality, street, additionalInfo);
    }

    public bool Equals(Address? other) =>
        other is not null &&
        City == other.City &&
        Municipality == other.Municipality &&
        Street == other.Street;

    public override bool Equals(object? obj) => Equals(obj as Address);
    public override int GetHashCode() => HashCode.Combine(City, Municipality, Street);

    public override string ToString()
    {
        var result = $"{Street}, {Municipality}, {City}";
        if (!string.IsNullOrWhiteSpace(AdditionalInfo))
            result += $" ({AdditionalInfo})";
        return result;
    }
}