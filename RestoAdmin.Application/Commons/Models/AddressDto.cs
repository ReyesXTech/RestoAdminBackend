using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Application.Common.Models;

public record AddressDto(
    string City,
    string Municipality,
    string Street,
    string? AdditionalInfo
);