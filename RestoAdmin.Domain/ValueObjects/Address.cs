using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.ValueObjects;

public class Address : IEquatable<Address>
{
    public string City { get; }
    public string Municipality { get; }
    public string MainStreet { get; }
    public string Street1 { get; }
    public string? Street2 { get; }
    public string HouseNumber { get; }
    public string? ApartmentNumber { get; }
    public string? AdditionalInfo { get; }

    private Address(string mainStreet, string city, string municipality, string street1, string? street2, string houseNumber, string? apartmentNumber, string? additionalInfo)
    {
        MainStreet = mainStreet.Trim();
        City = city.Trim();
        Municipality = municipality.Trim();
        Street1 = street1.Trim();
        Street2 = street2?.Trim();
        HouseNumber = houseNumber.Trim();
        ApartmentNumber = apartmentNumber?.Trim();
        AdditionalInfo = additionalInfo?.Trim();
    }

    public static Address Create(string mainStreet, string city, string municipality, string street1, string? street2, string houseNumber, string? apartmentNumber = null, string? additionalInfo = null)
    {
        if (string.IsNullOrWhiteSpace(mainStreet)) throw new DomainValidationException(nameof(MainStreet), "La calle principal es requerida.");
        if (string.IsNullOrWhiteSpace(city)) throw new DomainValidationException(nameof(City), "La ciudad es requerida.");
        if (string.IsNullOrWhiteSpace(municipality)) throw new DomainValidationException(nameof(Municipality), "El municipio es requerido.");
        if (string.IsNullOrWhiteSpace(street1)) throw new DomainValidationException(nameof(Street1), "Una calle secundaria es requerida.");

        return new Address(mainStreet, city, municipality, street1, street2, houseNumber, apartmentNumber, additionalInfo);
    }

    public bool Equals(Address? other) => other is not null && MainStreet == other.MainStreet && City == other.City && Municipality == other.Municipality && Street1 == other.Street1;
    public override bool Equals(object? obj) => Equals(obj as Address);
    public override int GetHashCode() => HashCode.Combine(MainStreet, City, Municipality, Street1);
    public override string ToString() => $"{MainStreet}, {City}";
}
