namespace RestoAdmin.Domain.ValueObjects;

/// <summary>
/// Datos públicos del restaurante que el bot usa para responder: identidad,
/// ubicación, contacto, horario y condiciones de servicio.
///
/// Todos los campos son opcionales a nivel de base de datos para permitir
/// guardar borradores durante el onboarding. La aplicación calcula qué falta
/// para considerar el perfil "completo" y recién entonces el bot lo usa.
/// </summary>
public record TenantProfileData(
    string? Description,
    string? Cuisine,
    string? PriceRange,
    string? AddressCity,
    string? AddressMunicipality,
    string? AddressStreet,
    string? AddressReference,
    string? AddressCountry,
    string? PostalCode,
    double? Latitude,
    double? Longitude,
    string? PublicPhone,
    string? WhatsApp,
    string? PublicEmail,
    string? Website,
    string? Instagram,
    string? Facebook,
    string? OpeningHoursJson,
    string? LogoUrl,
    string? CoverUrl,
    decimal? DeliveryFee,
    decimal? MinimumOrder,
    string? DeliveryZones,
    bool CourierEnabled
);
