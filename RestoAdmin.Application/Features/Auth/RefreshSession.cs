using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Application.Common.Security;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Features.Auth;

/// <summary>
/// Renueva la sesión con el refresh token. Rota el token: el usado queda revocado
/// y se emite uno nuevo. Si llega un token ya revocado se asume robo y se
/// revocan todas las sesiones del usuario.
/// </summary>
public record RefreshSessionCommand(string RefreshToken) : IRequest<LoginResponse>, ISensitiveRequest;

public class RefreshSessionCommandValidator : AbstractValidator<RefreshSessionCommand>
{
    public RefreshSessionCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public class RefreshSessionCommandHandler : IRequestHandler<RefreshSessionCommand, LoginResponse>
{
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IUserRepository _userRepository;
    private readonly IJwtService _jwtService;
    private readonly JwtSettings _jwtSettings;
    private readonly IRequestContext _requestContext;
    private readonly PlatformSettings _platform;

    public RefreshSessionCommandHandler(
        IRefreshTokenRepository refreshTokens,
        IUserRepository userRepository,
        IJwtService jwtService,
        JwtSettings jwtSettings,
        IRequestContext requestContext,
        PlatformSettings platform)
    {
        _refreshTokens = refreshTokens;
        _userRepository = userRepository;
        _jwtService = jwtService;
        _jwtSettings = jwtSettings;
        _requestContext = requestContext;
        _platform = platform;
    }

    public async Task<LoginResponse> Handle(RefreshSessionCommand request, CancellationToken cancellationToken)
    {
        var hash = SecureToken.Hash(request.RefreshToken);
        var stored = await _refreshTokens.GetByHashAsync(hash, cancellationToken);

        if (stored is null)
            throw new ValidationException("Sesión no válida. Inicia sesión de nuevo.");

        if (!stored.IsActive)
        {
            // Reutilización de un token ya revocado: posible robo. Se cierran
            // todas las sesiones del usuario por precaución.
            if (stored.RevokedAtUtc is not null)
                await _refreshTokens.RevokeAllForUserAsync(stored.UserId, cancellationToken);

            throw new ValidationException("Sesión caducada. Inicia sesión de nuevo.");
        }

        var user = await _userRepository.GetByIdGlobalAsync(stored.UserId, cancellationToken);
        if (user is null || !user.IsActive)
            throw new ValidationException("Sesión no válida. Inicia sesión de nuevo.");

        stored.Revoke();

        var rawRefresh = SecureToken.Create();
        var refreshExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);
        await _refreshTokens.CreateAsync(
            new RefreshToken(user.Id, SecureToken.Hash(rawRefresh), refreshExpiresAt, _requestContext.IpAddress),
            cancellationToken);

        var accessToken = _jwtService.GenerateToken(user.Id, user.FullName, user.Role.ToString(), user.TenantId);
        var accessExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes);

        var isPlatformOwner = !string.IsNullOrWhiteSpace(user.Email)
            && string.Equals(user.Email, _platform.OwnerEmail.Trim(), StringComparison.OrdinalIgnoreCase);

        return new LoginResponse(
            user.Id,
            user.FullName,
            user.Role.ToString(),
            user.Email,
            accessToken,
            accessExpiresAt,
            rawRefresh,
            refreshExpiresAt,
            isPlatformOwner);
    }
}
