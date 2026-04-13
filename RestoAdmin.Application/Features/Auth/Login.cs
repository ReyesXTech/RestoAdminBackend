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
    private readonly IJwtService _jwtService;
    private readonly IPasswordHasher _passwordHasher;

    public LoginCommandHandler(
        IUserRepository userRepository,
        IJwtService jwtService,
        IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _jwtService = jwtService;
        _passwordHasher = passwordHasher;
    }

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByCredentialsAsync(request.FullName, cancellationToken);

        if (user is null || !user.IsActive)
            throw new ValidationException("Credenciales inválidas.");

        bool passwordValid = _passwordHasher.Verify(request.Password, user.PasswordHash);
        if (!passwordValid)
            throw new ValidationException("Credenciales inválidas.");

        user.RecordLogin();
        await _userRepository.UpdateAsync(user, cancellationToken);

        var token = _jwtService.GenerateToken(user.Id, user.FullName, user.Role.ToString());

        return new LoginResponse(user.Id, user.FullName, user.Role.ToString(), token);
    }
}