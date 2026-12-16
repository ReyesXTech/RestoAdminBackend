using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.Tenant;

/// <summary>
/// Perfil público del restaurante + datos que el bot usa para responder.
/// Los campos opcionales pueden venir null mientras el onboarding está incompleto.
/// </summary>
public record GetTenantProfileQuery : IRequest<TenantProfileResponse>;

public record TenantProfileResponse(
    string Name,
    string Slug,
    string Currency,
    string TimeZone,
    string DeliveryFeeMode,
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
    bool CourierEnabled,
    string? PaymentInstructions,
    int? DeliveryEstimateMinutes,
    bool IsComplete,
    IReadOnlyList<string> MissingFields
);

public class GetTenantProfileQueryHandler : IRequestHandler<GetTenantProfileQuery, TenantProfileResponse>
{
    private readonly ITenantRepository _tenants;
    private readonly ITenantProvider _tenantProvider;

    public GetTenantProfileQueryHandler(ITenantRepository tenants, ITenantProvider tenantProvider)
    {
        _tenants = tenants;
        _tenantProvider = tenantProvider;
    }

    public async Task<TenantProfileResponse> Handle(GetTenantProfileQuery request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantProvider.TenantId
            ?? throw new DomainException("No hay restaurante resuelto.");

        var tenant = await _tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new DomainException("El restaurante no existe.");

        var missing = new List<string>();

        if (string.IsNullOrWhiteSpace(tenant.Description)) missing.Add("Descripción");
        if (string.IsNullOrWhiteSpace(tenant.AddressStreet) ||
            string.IsNullOrWhiteSpace(tenant.AddressMunicipality) ||
            string.IsNullOrWhiteSpace(tenant.AddressCity))
            missing.Add("Dirección");
        if (!tenant.Latitude.HasValue || !tenant.Longitude.HasValue) missing.Add("Ubicación en el mapa");
        if (string.IsNullOrWhiteSpace(tenant.PublicPhone) && string.IsNullOrWhiteSpace(tenant.WhatsApp))
            missing.Add("Teléfono o WhatsApp");
        if (string.IsNullOrWhiteSpace(tenant.OpeningHoursJson)) missing.Add("Horario");
        if (string.IsNullOrWhiteSpace(tenant.PaymentInstructions)) missing.Add("Instrucciones de pago");

        return new TenantProfileResponse(
            tenant.Name,
            tenant.Slug,
            tenant.Currency,
            tenant.TimeZone,
            tenant.DeliveryFeeMode.ToString(),
            tenant.Description,
            tenant.Cuisine,
            tenant.PriceRange,
            tenant.AddressCity,
            tenant.AddressMunicipality,
            tenant.AddressStreet,
            tenant.AddressReference,
            tenant.AddressCountry,
            tenant.PostalCode,
            tenant.Latitude,
            tenant.Longitude,
            tenant.PublicPhone,
            tenant.WhatsApp,
            tenant.PublicEmail,
            tenant.Website,
            tenant.Instagram,
            tenant.Facebook,
            tenant.OpeningHoursJson,
            tenant.LogoUrl,
            tenant.CoverUrl,
            tenant.DeliveryFee,
            tenant.MinimumOrder,
            tenant.DeliveryZones,
            tenant.CourierEnabled,
            tenant.PaymentInstructions,
            tenant.DeliveryEstimateMinutes,
            missing.Count == 0,
            missing);
    }
}
