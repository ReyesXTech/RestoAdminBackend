using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.Tenant;

public record GetTenantSettingsQuery : IRequest<TenantSettingsResponse>;

public record TenantSettingsResponse(
    string Name,
    string Slug,
    string Status,
    DateTime? TrialEndsAtUtc,
    string Currency,
    string TimeZone,
    string? PaymentInstructions,
    int? DeliveryEstimateMinutes
);

public class GetTenantSettingsQueryHandler : IRequestHandler<GetTenantSettingsQuery, TenantSettingsResponse>
{
    private readonly ITenantRepository _tenants;
    private readonly ITenantProvider _tenantProvider;

    public GetTenantSettingsQueryHandler(ITenantRepository tenants, ITenantProvider tenantProvider)
    {
        _tenants = tenants;
        _tenantProvider = tenantProvider;
    }

    public async Task<TenantSettingsResponse> Handle(GetTenantSettingsQuery request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantProvider.TenantId
            ?? throw new DomainException("No hay restaurante resuelto.");

        var tenant = await _tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new DomainException("El restaurante no existe.");

        return new TenantSettingsResponse(
            tenant.Name,
            tenant.Slug,
            tenant.Status.ToString(),
            tenant.TrialEndsAtUtc,
            tenant.Currency,
            tenant.TimeZone,
            tenant.PaymentInstructions,
            tenant.DeliveryEstimateMinutes);
    }
}
