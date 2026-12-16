using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.Auth;

/// <summary>Devuelve el usuario de la sesión actual (para restaurar el frontend).</summary>
public record GetMeQuery : IRequest<MeResponse>;

public record MeResponse(Guid Id, string FullName, string? Email, string Role, Guid TenantId, bool IsPlatformOwner);

public class GetMeQueryHandler : IRequestHandler<GetMeQuery, MeResponse>
{
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _userRepository;
    private readonly PlatformSettings _platform;

    public GetMeQueryHandler(
        ICurrentUserService currentUser,
        IUserRepository userRepository,
        PlatformSettings platform)
    {
        _currentUser = currentUser;
        _userRepository = userRepository;
        _platform = platform;
    }

    public async Task<MeResponse> Handle(GetMeQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId
            ?? throw new DomainException("No hay sesión activa.");

        var user = await _userRepository.GetByIdGlobalAsync(userId, cancellationToken)
            ?? throw new DomainException("El usuario de la sesión no existe.");

        var isPlatformOwner = !string.IsNullOrWhiteSpace(user.Email)
            && string.Equals(user.Email, _platform.OwnerEmail.Trim(), StringComparison.OrdinalIgnoreCase);

        return new MeResponse(user.Id, user.FullName, user.Email, user.Role.ToString(), user.TenantId, isPlatformOwner);
    }
}
