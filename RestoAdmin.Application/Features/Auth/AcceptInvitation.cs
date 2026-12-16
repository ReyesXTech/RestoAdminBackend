using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Security;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.Auth;

/// <summary>
/// Crea la cuenta a partir de una invitación válida.
///
/// Es el único flujo (junto con el seed) que fija el tenant a mano: aquí no hay
/// sesión todavía, porque la persona aún no tiene cuenta. El tenant sale de la
/// propia invitación.
/// </summary>
public record AcceptInvitationCommand(string Token, string Password) : IRequest, ISensitiveRequest;

public class AcceptInvitationCommandValidator : AbstractValidator<AcceptInvitationCommand>
{
    public AcceptInvitationCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(10).WithMessage("La contraseña debe tener al menos 10 caracteres.")
            .Matches("[A-Za-z]").WithMessage("La contraseña debe incluir al menos una letra.")
            .Matches("[0-9]").WithMessage("La contraseña debe incluir al menos un número.");
    }
}

public class AcceptInvitationCommandHandler : IRequestHandler<AcceptInvitationCommand>
{
    private readonly ITenantInvitationRepository _invitationRepository;
    private readonly IUserRepository _userRepository;
    private readonly ITenantScope _tenantScope;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuthAuditLogRepository _audit;
    private readonly IRequestContext _requestContext;
    private readonly ILogger<AcceptInvitationCommandHandler> _logger;

    public AcceptInvitationCommandHandler(
        ITenantInvitationRepository invitationRepository,
        IUserRepository userRepository,
        ITenantScope tenantScope,
        IPasswordHasher passwordHasher,
        IAuthAuditLogRepository audit,
        IRequestContext requestContext,
        ILogger<AcceptInvitationCommandHandler> logger)
    {
        _invitationRepository = invitationRepository;
        _userRepository = userRepository;
        _tenantScope = tenantScope;
        _passwordHasher = passwordHasher;
        _audit = audit;
        _requestContext = requestContext;
        _logger = logger;
    }

    public async Task Handle(AcceptInvitationCommand request, CancellationToken cancellationToken)
    {
        var hash = PasswordToken.Hash(request.Token);
        var invitation = await _invitationRepository.GetByHashAsync(hash, cancellationToken);

        if (invitation is null || !invitation.IsValid)
            throw new ValidationException("La invitación no es válida o ha caducado.");

        var alreadyRegistered = await _userRepository.GetByEmailAsync(invitation.Email, cancellationToken);
        if (alreadyRegistered is not null)
            throw new ValidationException("Ya existe una cuenta con ese email. Inicia sesión.");

        PhoneNumber phone;
        try
        {
            phone = PhoneNumber.Create(invitation.Phone);
        }
        catch (Exception)
        {
            throw new ValidationException("El teléfono de la invitación no es válido. Pide que te la envíen de nuevo.");
        }

        // A partir de aquí el DbContext escribe en el restaurante de la invitación.
        _tenantScope.Begin(invitation.TenantId);

        var user = new Domain.Entities.User(
            invitation.FullName,
            invitation.Role,
            _passwordHasher.Hash(request.Password),
            phone,
            invitation.Email);

        await _userRepository.CreateAsync(user, cancellationToken);

        invitation.MarkAccepted();
        await _invitationRepository.SaveChangesAsync(cancellationToken);

        await SafeAuditAsync(invitation.Email, invitation.TenantId, user.Id, cancellationToken);
    }

    private async Task SafeAuditAsync(string email, Guid tenantId, Guid userId, CancellationToken ct)
    {
        try
        {
            await _audit.AddAsync(
                new AuthAuditLog(AuthAuditEvents.InvitationAccepted, true, tenantId, email, userId,
                    _requestContext.IpAddress, _requestContext.UserAgent),
                ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo registrar la auditoría de {Event}", AuthAuditEvents.InvitationAccepted);
        }
    }
}
