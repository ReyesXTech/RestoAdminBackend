using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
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

public record LoginResponse(Guid UserId, string FullName, string Role, string Token);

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

    public LoginCommandHandler(
        IUserRepository userRepository,
        ITenantRepository tenantRepository,
        ITenantProvider tenantProvider,
        IJwtService jwtService,
        IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _tenantRepository = tenantRepository;
        _tenantProvider = tenantProvider;
        _jwtService = jwtService;
        _passwordHasher = passwordHasher;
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
                throw new ValidationException("Credenciales inválidas.");

            tenantId = user.TenantId;
        }
        else
        {
            // Camino histórico: usuario dentro de un tenant.
            tenantId = await ResolveTenantAsync(cancellationToken);
            user = await _userRepository.GetByCredentialsAsync(identifier, tenantId, cancellationToken);
        }

        if (user is null || !user.IsActive)
            throw new ValidationException("Credenciales inválidas.");

        bool passwordValid = _passwordHasher.Verify(request.Password, user.PasswordHash);
        if (!passwordValid)
            throw new ValidationException("Credenciales inválidas.");

        user.RecordLogin();
        await _userRepository.UpdateAsync(user, cancellationToken);

        var token = _jwtService.GenerateToken(user.Id, user.FullName, user.Role.ToString(), tenantId);

        return new LoginResponse(user.Id, user.FullName, user.Role.ToString(), token);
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
