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

        //Medidas de seguridad para evitar errores que pueda introducir el agente.
        // Normalizar: recortar espacios
        string s1 = street1?.Trim() ?? string.Empty;
        string s2 = street2?.Trim() ?? string.Empty;

        bool hasStreet1 = !string.IsNullOrEmpty(s1);
        bool hasStreet2 = !string.IsNullOrEmpty(s2);

        if (!hasStreet1 && !hasStreet2)
            throw new DomainValidationException("street", "Debe proporcionar al menos una calle (Calle 1 o Calle 2).");

        // Si solo una calle tiene valor, la convertimos en Street1
        string finalStreet1, finalStreet2;
        if (hasStreet1 && hasStreet2)
        {
            finalStreet1 = s1;
            finalStreet2 = s2;
        }
        else if (hasStreet1)
        {
            finalStreet1 = s1;
            finalStreet2 = null;
        }
        else // solo hasStreet2
        {
            finalStreet1 = s2;
            finalStreet2 = null;
        }

        if (!ContainsAtLeastOneDigit(houseNumber))
            throw new DomainValidationException(nameof(houseNumber), "El número de casa debe contener al menos un número.");
        if (!string.IsNullOrWhiteSpace(apartmentNumber) && !ContainsAtLeastOneDigit(apartmentNumber))
            throw new DomainValidationException(nameof(apartmentNumber), "El número de apartamento debe contener al menos un número.");

        return new Address(mainStreet, city, municipality, street1, street2, houseNumber, apartmentNumber, additionalInfo);
    }

    private static bool ContainsAtLeastOneDigit(string input)
    {
        foreach (char c in input)
        {
            if (char.IsDigit(c)) return true;
        }
        return false;
    }

    public bool Equals(Address? other) => other is not null && MainStreet == other.MainStreet && City == other.City && Municipality == other.Municipality && Street1 == other.Street1;
    public override bool Equals(object? obj) => Equals(obj as Address);
    public override int GetHashCode() => HashCode.Combine(MainStreet, City, Municipality, Street1);
    public override string ToString()
    {
        var apartment = ApartmentNumber != null ? $" Apt. {ApartmentNumber}" : "";
        var street2 = Street2 != null ? $" / {Street2}" : "";
        var additional = AdditionalInfo != null ? $", {AdditionalInfo}" : "";
        return $"{MainStreet} #{HouseNumber}{apartment}, {Street1}{street2}, {Municipality}, {City}{additional}";
    }
}
