using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Email;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Application.Common.Security;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.User;

/// <summary>
/// Invita a una persona a este restaurante. La cuenta no se crea aquí: se crea
/// cuando la persona acepta y elige su contraseña.
/// </summary>
public record CreateInvitationCommand(
    string FullName,
    string Email,
    string Phone,
    UserRole Role
) : IRequest<Guid>;

public class CreateInvitationCommandValidator : AbstractValidator<CreateInvitationCommand>
{
    public CreateInvitationCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email)
            .NotEmpty()
            .MaximumLength(Domain.Entities.User.MaxEmailLength)
            .EmailAddress().WithMessage("El email no tiene un formato válido.");
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Role).IsInEnum();
    }
}

public class CreateInvitationCommandHandler : IRequestHandler<CreateInvitationCommand, Guid>
{
    private static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);

    private readonly ITenantInvitationRepository _invitationRepository;
    private readonly IUserRepository _userRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly ITenantProvider _tenantProvider;
    private readonly IEmailService _emailService;
    private readonly ICurrentUserService _currentUserService;
    private readonly FrontendSettings _frontend;
    private readonly ILogger<CreateInvitationCommandHandler> _logger;

    public CreateInvitationCommandHandler(
        ITenantInvitationRepository invitationRepository,
        IUserRepository userRepository,
        ITenantRepository tenantRepository,
        ITenantProvider tenantProvider,
        IEmailService emailService,
        ICurrentUserService currentUserService,
        FrontendSettings frontend,
        ILogger<CreateInvitationCommandHandler> logger)
    {
        _invitationRepository = invitationRepository;
        _userRepository = userRepository;
        _tenantRepository = tenantRepository;
        _tenantProvider = tenantProvider;
        _emailService = emailService;
        _currentUserService = currentUserService;
        _frontend = frontend;
        _logger = logger;
    }

    public async Task<Guid> Handle(CreateInvitationCommand request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantProvider.TenantId
            ?? throw new DomainException("No hay restaurante resuelto para invitar.");

        // No se invita a quien ya tiene cuenta.
        var existingUser = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (existingUser is not null)
            throw new ValidationException("Ya existe una cuenta con ese email.");

        var tenant = await _tenantRepository.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new DomainException("El restaurante no existe.");

        // Una invitación nueva invalida las pendientes para el mismo email.
        await _invitationRepository.InvalidatePendingAsync(tenantId, request.Email, cancellationToken);

        var rawToken = PasswordToken.Create();
        var invitation = new TenantInvitation(
            tenantId,
            request.Email,
            request.FullName,
            request.Phone,
            request.Role,
            PasswordToken.Hash(rawToken),
            DateTime.UtcNow.Add(InvitationLifetime),
            _currentUserService.UserId);

        await _invitationRepository.CreateAsync(invitation, cancellationToken);

        var link = $"{_frontend.BaseUrl.TrimEnd('/')}/accept-invitation?token={rawToken}";

        try
        {
            await _emailService.SendAsync(
                new EmailMessage(
                    invitation.Email,
                    $"Te invitaron a {tenant.Name} en RestoAdmin",
                    EmailTemplates.Invitation(invitation.FullName, tenant.Name, link),
                    $"Crea tu contraseña: {link}"),
                cancellationToken);
        }
        catch (Exception ex)
        {
            // La invitación queda creada; se puede reenviar. No ocultamos el error en el log.
            _logger.LogError(ex, "No se pudo enviar la invitación a {Email}", invitation.Email);
        }

        return invitation.Id;
    }
}
