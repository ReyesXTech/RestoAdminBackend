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
    string Phone,
    UserRole Role,
    string Password
) : IRequest<Guid>;

public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6);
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
        // Solo admin puede crear usuarios (según CanManageUsers)
       // if (!_currentUserService.IsAuthenticated || _currentUserService.Role != "Admin")
           // throw new DomainException("Solo administradores pueden crear usuarios.");

        // Verificar si ya existe un usuario con el mismo nombre completo
        var existing = await _userRepository.GetByCredentialsAsync(request.FullName, cancellationToken);
        if (existing is not null)
            throw new ValidationException("Ya existe un usuario con ese nombre.");

        var passwordHash = _passwordHasher.Hash(request.Password);

        // Crear el ValueObject PhoneNumber (requerido)
        var phone = PhoneNumber.Create(request.Phone); // asumiendo que request.Phone es string

        var user = new Domain.Entities.User(request.FullName, request.Role, passwordHash, phone);


        return await _userRepository.CreateAsync(user, cancellationToken);
    }
}