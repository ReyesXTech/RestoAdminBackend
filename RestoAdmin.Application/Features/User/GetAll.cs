using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;

namespace RestoAdmin.Application.Features.User;

public record GetAllUsersQuery : IRequest<List<UserResponse>>;

public record UserResponse(
    Guid Id,
    string FullName,
    string? Email,
    string? Phone,
    string Role,
    DateTime CreatedAtUtc,
    DateTime? LastLoginUtc,
    bool IsActive
);

public class GetAllUsersQueryHandler : IRequestHandler<GetAllUsersQuery, List<UserResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetAllUsersQueryHandler(IUserRepository userRepository, ICurrentUserService currentUserService)
    {
        _userRepository = userRepository;
        _currentUserService = currentUserService;
    }

    public async Task<List<UserResponse>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
    {
        // Solo admin puede ver todos los usuarios
        if (_currentUserService.Role != "Admin")
            throw new Domain.Exceptions.DomainException("No autorizado.");

        var users = await _userRepository.GetAllAsync(cancellationToken);
        return users.Select(u => new UserResponse(
            u.Id,
            u.FullName,
            u.Email,
            u.Phone?.ToDisplayString(),
            u.Role.ToString(),
            u.CreatedAtUtc,
            u.LastLoginUtc,
            u.IsActive
        )).ToList();
    }
}