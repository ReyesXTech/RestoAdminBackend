using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.Tenant;

/// <summary>
/// Guarda el perfil público. Se permite guardar incompleto (borrador);
/// la respuesta de <see cref="GetTenantProfileQuery"/> dice qué falta.
/// </summary>
public record UpdateTenantProfileCommand(
    string Name,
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
    string? DeliveryFeeMode
) : IRequest;

public class UpdateTenantProfileCommandValidator : AbstractValidator<UpdateTenantProfileCommand>
{
    public UpdateTenantProfileCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(RestoAdmin.Domain.Entities.Tenant.MaxNameLength);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.Cuisine).MaximumLength(100);
        RuleFor(x => x.PriceRange).MaximumLength(20);

        RuleFor(x => x.AddressCity).MaximumLength(100);
        RuleFor(x => x.AddressMunicipality).MaximumLength(100);
        RuleFor(x => x.AddressStreet).MaximumLength(200);
        RuleFor(x => x.AddressReference).MaximumLength(500);
        RuleFor(x => x.AddressCountry).MaximumLength(100);
        RuleFor(x => x.PostalCode).MaximumLength(20);

        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90).When(x => x.Latitude.HasValue);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180).When(x => x.Longitude.HasValue);

        RuleFor(x => x.PublicPhone).MaximumLength(30);
        RuleFor(x => x.WhatsApp).MaximumLength(30);
        RuleFor(x => x.PublicEmail).EmailAddress().MaximumLength(200).When(x => !string.IsNullOrWhiteSpace(x.PublicEmail));
        RuleFor(x => x.Website).MaximumLength(300);
        RuleFor(x => x.Instagram).MaximumLength(200);
        RuleFor(x => x.Facebook).MaximumLength(200);

        RuleFor(x => x.OpeningHoursJson).MaximumLength(4000);
        RuleFor(x => x.LogoUrl).MaximumLength(500);
        RuleFor(x => x.CoverUrl).MaximumLength(500);

        RuleFor(x => x.DeliveryFee)
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(1_000_000)
            .When(x => x.DeliveryFee.HasValue);
        RuleFor(x => x.MinimumOrder)
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(1_000_000)
            .When(x => x.MinimumOrder.HasValue);
        RuleFor(x => x.DeliveryZones).MaximumLength(4000);

        RuleFor(x => x.PaymentInstructions).MaximumLength(1000);
        RuleFor(x => x.DeliveryEstimateMinutes)
            .InclusiveBetween(0, 240)
            .When(x => x.DeliveryEstimateMinutes.HasValue);
        RuleFor(x => x.DeliveryFeeMode)
            .Must(value => Enum.TryParse<DeliveryFeeMode>(value, true, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.DeliveryFeeMode))
            .WithMessage("El modo de cobro del envío es inválido.");
    }
}

public class UpdateTenantProfileCommandHandler : IRequestHandler<UpdateTenantProfileCommand>
{
    private readonly ITenantRepository _tenants;
    private readonly ITenantProvider _tenantProvider;

    public UpdateTenantProfileCommandHandler(ITenantRepository tenants, ITenantProvider tenantProvider)
    {
        _tenants = tenants;
        _tenantProvider = tenantProvider;
    }

    public async Task Handle(UpdateTenantProfileCommand request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantProvider.TenantId
            ?? throw new DomainException("No hay restaurante resuelto.");

        var tenant = await _tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new DomainException("El restaurante no existe.");

        var name = request.Name.Trim();
        if (!string.Equals(tenant.Name, name, StringComparison.Ordinal))
            tenant.Rename(name);

        tenant.UpdateProfile(new TenantProfileData(
            request.Description,
            request.Cuisine,
            request.PriceRange,
            request.AddressCity,
            request.AddressMunicipality,
            request.AddressStreet,
            request.AddressReference,
            request.AddressCountry,
            request.PostalCode,
            request.Latitude,
            request.Longitude,
            request.PublicPhone,
            request.WhatsApp,
            request.PublicEmail,
            request.Website,
            request.Instagram,
            request.Facebook,
            request.OpeningHoursJson,
            request.LogoUrl,
            request.CoverUrl,
            request.DeliveryFee,
            request.MinimumOrder,
            request.DeliveryZones,
            request.CourierEnabled));

        tenant.UpdateCheckoutSettings(request.PaymentInstructions, request.DeliveryEstimateMinutes);

        if (!string.IsNullOrWhiteSpace(request.DeliveryFeeMode) &&
            Enum.TryParse<DeliveryFeeMode>(request.DeliveryFeeMode, true, out var mode))
            tenant.SetDeliveryFeeMode(mode);

        await _tenants.UpdateAsync(tenant, cancellationToken);
    }
}
