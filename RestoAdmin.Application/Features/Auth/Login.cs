using MediatR;
using FluentValidation;
using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Application.Common.Security;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Features.Auth;

/// <summary>
/// Login solo con email. El email es único en todo el sistema, así que de ahí
/// sale directamente el restaurante; no hay ambigüedad entre tenants.
/// </summary>
public record LoginCommand(string Identifier, string Password) : IRequest<LoginResponse>, ISensitiveRequest;

public record LoginResponse(
    Guid UserId,
    string FullName,
    string Role,
    string? Email,
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    bool IsPlatformOwner);

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Identifier)
            .NotEmpty().WithMessage("El email es requerido.")
            .MaximumLength(320)
            .EmailAddress().WithMessage("El email no tiene un formato válido.");
        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("La contraseña es requerida.");
    }
}

public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponse>
{
    private readonly IUserRepository _userRepository;
    private readonly IJwtService _jwtService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuthAuditLogRepository _audit;
    private readonly IRequestContext _requestContext;
    private readonly ILogger<LoginCommandHandler> _logger;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly JwtSettings _jwtSettings;
    private readonly PlatformSettings _platform;
    private readonly SecuritySettings _security;

    public LoginCommandHandler(
        IUserRepository userRepository,
        IJwtService jwtService,
        IPasswordHasher passwordHasher,
        IAuthAuditLogRepository audit,
        IRequestContext requestContext,
        ILogger<LoginCommandHandler> logger,
        IRefreshTokenRepository refreshTokens,
        JwtSettings jwtSettings,
        PlatformSettings platform,
        SecuritySettings security)
    {
        _userRepository = userRepository;
        _jwtService = jwtService;
        _passwordHasher = passwordHasher;
        _audit = audit;
        _requestContext = requestContext;
        _logger = logger;
        _refreshTokens = refreshTokens;
        _jwtSettings = jwtSettings;
        _platform = platform;
        _security = security;
    }

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = request.Identifier.Trim();

        // Acceso solo con email: es único en todo el sistema y de ahí sale el restaurante.
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);

        if (user is null || !user.IsActive)
        {
            await SafeAuditAsync(AuthAuditEvents.LoginFailed, false, user?.TenantId, user?.Email ?? email, user?.Id, cancellationToken);
            throw new ValidationException("Credenciales inválidas.");
        }

        var tenantId = user.TenantId;

        if (user.IsLockedOut)
        {
            await SafeAuditAsync(AuthAuditEvents.LoginFailed, false, user.TenantId, user.Email ?? email, user.Id, cancellationToken);
            throw new ValidationException(
                $"Demasiados intentos fallidos. Intenta de nuevo en {_security.LockoutMinutes} minutos.");
        }

        bool passwordValid = _passwordHasher.Verify(request.Password, user.PasswordHash);
        if (!passwordValid)
        {
            user.RegisterFailedLogin(
                _security.MaxLoginAttempts,
                TimeSpan.FromMinutes(_security.LockoutMinutes));

            await _userRepository.UpdateAsync(user, cancellationToken);
            await SafeAuditAsync(AuthAuditEvents.LoginFailed, false, user.TenantId, user.Email ?? email, user.Id, cancellationToken);

            throw new ValidationException("Credenciales inválidas.");
        }

        user.RecordLogin();
        await _userRepository.UpdateAsync(user, cancellationToken);

        var token = _jwtService.GenerateToken(user.Id, user.FullName, user.Role.ToString(), tenantId);
        var accessExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes);

        // Refresh rotativo: se guarda hasheado y viaja en cookie httpOnly.
        var rawRefresh = SecureToken.Create();
        var refreshExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);
        await _refreshTokens.CreateAsync(
            new RefreshToken(user.Id, SecureToken.Hash(rawRefresh), refreshExpiresAt, _requestContext.IpAddress),
            cancellationToken);

        await SafeAuditAsync(AuthAuditEvents.Login, true, tenantId, user.Email ?? email, user.Id, cancellationToken);

        var isPlatformOwner = !string.IsNullOrWhiteSpace(user.Email)
            && string.Equals(user.Email, _platform.OwnerEmail.Trim(), StringComparison.OrdinalIgnoreCase);

        return new LoginResponse(
            user.Id,
            user.FullName,
            user.Role.ToString(),
            user.Email,
            token,
            accessExpiresAt,
            rawRefresh,
            refreshExpiresAt,
            isPlatformOwner);
    }

    /// <summary>
    /// La auditoría nunca debe tumbar el login: si falla, se registra en el log y sigue.
    /// </summary>
    private async Task SafeAuditAsync(string eventName, bool success, Guid? tenantId, string? email, Guid? userId, CancellationToken ct)
    {
        try
        {
            await _audit.AddAsync(
                new AuthAuditLog(eventName, success, tenantId, email, userId, _requestContext.IpAddress, _requestContext.UserAgent),
                ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo registrar la auditoría de {Event}", eventName);
        }
    }

}
