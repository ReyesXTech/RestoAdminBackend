using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.Auth;

public record LoginCommand(string FullName, string Password) : IRequest<LoginResponse>, ISensitiveRequest;

public record LoginResponse(Guid UserId, string FullName, string Role, string Token);

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("El nombre de usuario es requerido.")
            .MaximumLength(200);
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
        var tenantId = await ResolveTenantAsync(cancellationToken);

        // Búsqueda explícita por (tenant, usuario): el login es la única operación
        // que se ejecuta antes de que el tenant esté en el contexto.
        var user = await _userRepository.GetByCredentialsAsync(request.FullName, tenantId, cancellationToken);

        if (user is null || !user.IsActive)
            throw new ValidationException("Credenciales inválidas.");

        bool passwordValid = _passwordHasher.Verify(request.Password, user.PasswordHash);
        if (!passwordValid)
            throw new ValidationException("Credenciales inválidas.");

        user.RecordLogin();
        await _userRepository.UpdateAsync(user, cancellationToken);

        // El token lleva el tenant: a partir de aquí todas las peticiones del
        // usuario quedan automáticamente acotadas a su restaurante.
        var token = _jwtService.GenerateToken(user.Id, user.FullName, user.Role.ToString(), tenantId);

        return new LoginResponse(user.Id, user.FullName, user.Role.ToString(), token);
    }

    /// <summary>
    /// Decide a qué restaurante pertenece este login.
    ///
    /// 1. Si el request ya trae tenant (cabecera X-Tenant-Slug o subdominio), ese manda.
    /// 2. Mientras el sistema tenga UN solo restaurante (el piloto), se usa ese.
    /// 3. Con dos o más, hay que decir cuál: mejor un error claro que adivinar y
    ///    arriesgar un login cruzado entre restaurantes.
    ///
    /// Cuando se implemente la decisión D1 (ver bitácora), este método cambia.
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
                "Este sistema tiene varios restaurantes: indique a cuál pertenece (cabecera X-Tenant-Slug).")
        };
    }
}
