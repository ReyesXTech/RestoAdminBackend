using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Application.Common.Models;

public record AddressDto(
    string City,
    string Municipality,
    string MainStreet,
    string Street1,
    string? Street2,
    string HouseNumber,    
    string? ApartmentNumber,
    string? AdditionalInfo
);