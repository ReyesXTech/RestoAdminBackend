using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.User;

public record CreateUserCommand(
    string FullName,
    string Email,
    string Phone,
    UserRole Role,
    string Password
) : IRequest<Guid>;

public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El email es requerido para poder iniciar sesión.")
            .MaximumLength(Domain.Entities.User.MaxEmailLength)
            .EmailAddress().WithMessage("El email no tiene un formato válido.");
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(10).WithMessage("La contraseña debe tener al menos 10 caracteres.")
            .Matches("[A-Za-z]").WithMessage("La contraseña debe incluir al menos una letra.")
            .Matches("[0-9]").WithMessage("La contraseña debe incluir al menos un número.");
        RuleFor(x => x.Role).IsInEnum();
        RuleFor(x => x.Phone).MaximumLength(20);
    }
}

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, Guid>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUserService _currentUserService;

    public CreateUserCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ICurrentUserService currentUserService)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _currentUserService = currentUserService;
    }

    public async Task<Guid> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        // El email es único global: es el identificador de login.
        var emailTaken = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (emailTaken is not null)
            throw new ValidationException("Ya existe un usuario con ese email.");

        // Y el nombre sigue siendo único dentro del restaurante.
        var existing = await _userRepository.GetByCredentialsAsync(request.FullName, cancellationToken);
        if (existing is not null)
            throw new ValidationException("Ya existe un usuario con ese nombre en este restaurante.");

        var passwordHash = _passwordHasher.Hash(request.Password);

        var phone = PhoneNumber.Create(request.Phone);

        var user = new Domain.Entities.User(request.FullName, request.Role, passwordHash, phone, request.Email);

        return await _userRepository.CreateAsync(user, cancellationToken);
    }
}
