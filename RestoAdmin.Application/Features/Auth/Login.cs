using MediatR;
using FluentValidation;
using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Application.Common.Security;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.Auth;

/// <summary>
/// Login con email o con nombre de usuario.
///
/// - Si el identificador contiene '@', se trata como email y se busca en TODO el
///   sistema (el email es único global). De ahí sale el restaurante.
/// - Si no, se trata como nombre de usuario y se busca dentro del tenant
///   (resuelto por cabecera o, si solo hay uno, por defecto). Es el camino
///   histórico, que se mantiene como red de seguridad.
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
            .NotEmpty().WithMessage("El email o nombre de usuario es requerido.")
            .MaximumLength(320);
        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("La contraseña es requerida.");
    }
}

public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponse>
{
    private readonly IUserRepository _userRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly ITenantProvider _tenantProvider;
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
        ITenantRepository tenantRepository,
        ITenantProvider tenantProvider,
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
        _tenantRepository = tenantRepository;
        _tenantProvider = tenantProvider;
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
        var identifier = request.Identifier.Trim();
        Domain.Entities.User? user;
        Guid tenantId;

        if (identifier.Contains('@'))
        {
            // Camino nuevo: email global.
            user = await _userRepository.GetByEmailAsync(identifier, cancellationToken);

            if (user is null)
            {
                await SafeAuditAsync(AuthAuditEvents.LoginFailed, false, null, identifier, null, cancellationToken);
                throw new ValidationException("Credenciales inválidas.");
            }

            tenantId = user.TenantId;
        }
        else
        {
            // Camino histórico: usuario dentro de un tenant.
            tenantId = await ResolveTenantAsync(cancellationToken);
            user = await _userRepository.GetByCredentialsAsync(identifier, tenantId, cancellationToken);
        }

        if (user is null || !user.IsActive)
        {
            await SafeAuditAsync(AuthAuditEvents.LoginFailed, false, user?.TenantId, user?.Email ?? identifier, user?.Id, cancellationToken);
            throw new ValidationException("Credenciales inválidas.");
        }

        if (user.IsLockedOut)
        {
            await SafeAuditAsync(AuthAuditEvents.LoginFailed, false, user.TenantId, user.Email ?? identifier, user.Id, cancellationToken);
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
            await SafeAuditAsync(AuthAuditEvents.LoginFailed, false, user.TenantId, user.Email ?? identifier, user.Id, cancellationToken);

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

        await SafeAuditAsync(AuthAuditEvents.Login, true, tenantId, user.Email ?? identifier, user.Id, cancellationToken);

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

    /// <summary>
    /// Resuelve el restaurante para el login por nombre de usuario.
    ///
    /// 1. Si el request ya trae tenant (cabecera X-Tenant-Slug o subdominio), ese manda.
    /// 2. Mientras el sistema tenga UN solo restaurante (el piloto), se usa ese.
    /// 3. Con dos o más, hay que decir cuál: mejor un error claro que adivinar.
    /// </summary>
    private async Task<Guid> ResolveTenantAsync(CancellationToken ct)
    {
        if (_tenantProvider.IsResolved)
            return _tenantProvider.TenantId!.Value;

        var tenants = await _tenantRepository.GetAllAsync(ct);

        return tenants.Count switch
        {
            0 => throw new DomainException("No hay ningún restaurante configurado en el sistema."),
            1 => tenants[0].Id,
            _ => throw new ValidationException(
                "Este sistema tiene varios restaurantes: indique a cuál pertenece (cabecera X-Tenant-Slug) " +
                "o entre con su email.")
        };
    }
}
