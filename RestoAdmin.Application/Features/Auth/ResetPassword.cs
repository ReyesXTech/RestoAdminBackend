using FluentValidation;
using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Security;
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

    public ResetPasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordResetTokenRepository tokenRepository,
        IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _tokenRepository = tokenRepository;
        _passwordHasher = passwordHasher;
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

        token.MarkUsed();
        await _tokenRepository.InvalidateActiveForUserAsync(user.Id, cancellationToken);
        await _userRepository.UpdateAsync(user, cancellationToken);
    }
}
