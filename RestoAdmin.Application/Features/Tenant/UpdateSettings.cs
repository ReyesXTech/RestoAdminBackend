using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.Tenant;

/// <summary>
/// Datos operativos que el bot necesita para responder bien: cómo se paga y
/// cuánto tarda la entrega. Los edita el admin del restaurante.
/// </summary>
public record UpdateTenantSettingsCommand(
    string? PaymentInstructions,
    int? DeliveryEstimateMinutes
) : IRequest;

public class UpdateTenantSettingsCommandValidator : AbstractValidator<UpdateTenantSettingsCommand>
{
    public UpdateTenantSettingsCommandValidator()
    {
        RuleFor(x => x.PaymentInstructions).MaximumLength(1000);
        RuleFor(x => x.DeliveryEstimateMinutes)
            .InclusiveBetween(0, 240)
            .When(x => x.DeliveryEstimateMinutes.HasValue);
    }
}

public class UpdateTenantSettingsCommandHandler : IRequestHandler<UpdateTenantSettingsCommand>
{
    private readonly ITenantRepository _tenants;
    private readonly ITenantProvider _tenantProvider;

    public UpdateTenantSettingsCommandHandler(ITenantRepository tenants, ITenantProvider tenantProvider)
    {
        _tenants = tenants;
        _tenantProvider = tenantProvider;
    }

    public async Task Handle(UpdateTenantSettingsCommand request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantProvider.TenantId
            ?? throw new DomainException("No hay restaurante resuelto.");

        var tenant = await _tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new DomainException("El restaurante no existe.");

        tenant.UpdateCheckoutSettings(request.PaymentInstructions, request.DeliveryEstimateMinutes);
        await _tenants.UpdateAsync(tenant, cancellationToken);
    }
}
