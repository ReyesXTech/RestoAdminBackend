using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Security;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.Auth;

public record ResetPasswordCommand(string Token, string NewPassword) : IRequest, ISensitiveRequest;

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(10).WithMessage("La contraseña debe tener al menos 10 caracteres.")
            .Matches("[A-Za-z]").WithMessage("La contraseña debe incluir al menos una letra.")
            .Matches("[0-9]").WithMessage("La contraseña debe incluir al menos un número.");
    }
}

public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordResetTokenRepository _tokenRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuthAuditLogRepository _audit;
    private readonly IRequestContext _requestContext;
    private readonly ILogger<ResetPasswordCommandHandler> _logger;

    public ResetPasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordResetTokenRepository tokenRepository,
        IPasswordHasher passwordHasher,
        IAuthAuditLogRepository audit,
        IRequestContext requestContext,
        ILogger<ResetPasswordCommandHandler> logger)
    {
        _userRepository = userRepository;
        _tokenRepository = tokenRepository;
        _passwordHasher = passwordHasher;
        _audit = audit;
        _requestContext = requestContext;
        _logger = logger;
    }

    public async Task Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var hash = PasswordToken.Hash(request.Token);
        var token = await _tokenRepository.GetByHashAsync(hash, cancellationToken);

        if (token is null || !token.IsValid)
            throw new ValidationException("El enlace no es válido o ha caducado. Solicita uno nuevo.");

        var user = await _userRepository.GetByIdGlobalAsync(token.UserId, cancellationToken)
            ?? throw new ValidationException("El enlace no es válido o ha caducado. Solicita uno nuevo.");

        user.UpdatePassword(_passwordHasher.Hash(request.NewPassword));
        user.ResetFailedLogins();

        token.MarkUsed();
        await _tokenRepository.InvalidateActiveForUserAsync(user.Id, cancellationToken);
        await _userRepository.UpdateAsync(user, cancellationToken);

        await SafeAuditAsync(user.Email, user.TenantId, user.Id, cancellationToken);
    }

    private async Task SafeAuditAsync(string? email, Guid tenantId, Guid userId, CancellationToken ct)
    {
        try
        {
            await _audit.AddAsync(
                new AuthAuditLog(AuthAuditEvents.PasswordReset, true, tenantId, email, userId,
                    _requestContext.IpAddress, _requestContext.UserAgent),
                ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo registrar la auditoría de {Event}", AuthAuditEvents.PasswordReset);
        }
    }
}
