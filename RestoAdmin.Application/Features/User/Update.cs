using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Application.Features.User;

public record UpdateUserCommand(
    Guid Id,
    string FullName,
    string? Email,
    string? Phone,
    UserRole? Role,
    string? Password,
    bool? IsActive
) : IRequest;

public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email)
            .MaximumLength(Domain.Entities.User.MaxEmailLength)
            .EmailAddress().WithMessage("El email no tiene un formato válido.")
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Password)
            .MinimumLength(10).WithMessage("La contraseña debe tener al menos 10 caracteres.")
            .Matches("[A-Za-z]").WithMessage("La contraseña debe incluir al menos una letra.")
            .Matches("[0-9]").WithMessage("La contraseña debe incluir al menos un número.")
            .When(x => !string.IsNullOrEmpty(x.Password));
        RuleFor(x => x.Phone).MaximumLength(20);
        RuleFor(x => x.Role).IsInEnum().When(x => x.Role.HasValue);
    }
}

public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUserService _currentUserService;

    public UpdateUserCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ICurrentUserService currentUserService)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _currentUserService = currentUserService;
    }

    public async Task Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;
        // Owner (dueño del restaurante) y Admin pueden gestionar usuarios.
        var isAdmin = _currentUserService.Role is "Admin" or "Owner";

        // Solo admin o el propio usuario pueden editar (excepto cambiar rol y activación, solo admin)
        if (!isAdmin && currentUserId != request.Id)
            throw new DomainException("No tienes permiso para editar este usuario.");

        var user = await _userRepository.GetByIdAsync(request.Id, cancellationToken);
        if (user is null)
            throw new NotFoundException(nameof(User), request.Id);

        // Actualizar nombre y teléfono
        PhoneNumber? phone = null;
        if (!string.IsNullOrWhiteSpace(request.Phone))
            phone = PhoneNumber.Create(request.Phone);

        user.UpdateProfile(request.FullName, phone);

        // Cambio de email (opcional). Debe seguir siendo único en todo el sistema.
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var owner = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
            if (owner is not null && owner.Id != user.Id)
                throw new ValidationException("Ya existe otro usuario con ese email.");

            user.UpdateEmail(request.Email);
        }

        // Actualizar rol (solo admin)
        if (request.Role.HasValue && isAdmin)
            user.UpdateRole(request.Role.Value);

        // Activar/desactivar (solo admin)
        if (request.IsActive.HasValue && isAdmin)
        {
            if (request.IsActive.Value)
                user.Activate();
            else
                user.Deactivate();
        }

        // Actualizar contraseña si se proporciona
        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            var newHash = _passwordHasher.Hash(request.Password);
            user.UpdatePassword(newHash);
        }

        await _userRepository.UpdateAsync(user, cancellationToken);
    }
}