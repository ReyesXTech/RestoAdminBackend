using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Email;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Application.Common.Security;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using TenantEntity = RestoAdmin.Domain.Entities.Tenant;

namespace RestoAdmin.Application.Features.TenantRequests;

/// <summary>
/// Aprueba una solicitud: crea el restaurante (Trial), genera su slug único y
/// envía una invitación al contacto para que cree su contraseña como Owner.
/// </summary>
public record ApproveTenantRequestCommand(Guid Id) : IRequest<Guid>;

public class ApproveTenantRequestCommandHandler : IRequestHandler<ApproveTenantRequestCommand, Guid>
{
    private static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);

    private readonly ITenantRequestRepository _requests;
    private readonly ITenantRepository _tenants;
    private readonly ITenantInvitationRepository _invitations;
    private readonly IEmailService _email;
    private readonly PlatformOwnerGuard _ownerGuard;
    private readonly ICurrentUserService _currentUser;
    private readonly FrontendSettings _frontend;
    private readonly ILogger<ApproveTenantRequestCommandHandler> _logger;

    public ApproveTenantRequestCommandHandler(
        ITenantRequestRepository requests,
        ITenantRepository tenants,
        ITenantInvitationRepository invitations,
        IEmailService email,
        PlatformOwnerGuard ownerGuard,
        ICurrentUserService currentUser,
        FrontendSettings frontend,
        ILogger<ApproveTenantRequestCommandHandler> logger)
    {
        _requests = requests;
        _tenants = tenants;
        _invitations = invitations;
        _email = email;
        _ownerGuard = ownerGuard;
        _currentUser = currentUser;
        _frontend = frontend;
        _logger = logger;
    }

    public async Task<Guid> Handle(ApproveTenantRequestCommand request, CancellationToken cancellationToken)
    {
        await _ownerGuard.EnsureOwnerAsync(cancellationToken);

        var ownerUserId = _currentUser.UserId
            ?? throw new ForbiddenException("No hay usuario autenticado.");

        var tenantRequest = await _requests.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TenantRequest), request.Id);

        if (tenantRequest.Status != TenantRequestStatus.Pending)
            throw new ValidationException("La solicitud ya fue revisada.");

        var slug = await BuildUniqueSlugAsync(tenantRequest.RestaurantName, cancellationToken);
        var tenant = new TenantEntity(tenantRequest.RestaurantName, slug);

        // AddAsync guarda: a partir de aquí el tenant existe y tiene Id.
        await _tenants.AddAsync(tenant, cancellationToken);

        var rawToken = PasswordToken.Create();
        var invitation = new TenantInvitation(
            tenant.Id,
            tenantRequest.Email,
            tenantRequest.ContactName,
            tenantRequest.Phone,
            UserRole.Owner,
            PasswordToken.Hash(rawToken),
            DateTime.UtcNow.Add(InvitationLifetime),
            ownerUserId);

        await _invitations.CreateAsync(invitation, cancellationToken);

        tenantRequest.Approve(tenant.Id, ownerUserId);
        await _requests.SaveChangesAsync(cancellationToken);

        // El correo va después de guardar: si falla, la invitación ya existe y se
        // puede reenviar; el restaurante no se queda a medias.
        var link = $"{_frontend.BaseUrl.TrimEnd('/')}/accept-invitation?token={rawToken}";
        try
        {
            await _email.SendAsync(
                new EmailMessage(
                    invitation.Email,
                    $"Tu restaurante {tenant.Name} ya está en RestoAdmin",
                    EmailTemplates.Invitation(invitation.FullName, tenant.Name, link),
                    $"Crea tu contraseña: {link}"),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo enviar la invitación de {Tenant} a {Email}", tenant.Id, invitation.Email);
        }

        return tenant.Id;
    }

    private async Task<string> BuildUniqueSlugAsync(string restaurantName, CancellationToken ct)
    {
        var baseSlug = TenantEntity.NormalizeSlug(restaurantName);
        var candidate = baseSlug;

        for (var suffix = 2; suffix <= 100; suffix++)
        {
            if (!await _tenants.SlugExistsAsync(candidate, ct))
                return candidate;

            candidate = $"{baseSlug}-{suffix}";
        }

        throw new ValidationException("No se pudo generar un identificador único para el restaurante.");
    }
}
