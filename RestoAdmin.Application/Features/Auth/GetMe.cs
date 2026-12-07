using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.Auth;

/// <summary>Devuelve el usuario de la sesión actual (para restaurar el frontend).</summary>
public record GetMeQuery : IRequest<MeResponse>;

public record MeResponse(Guid Id, string FullName, string? Email, string Role, Guid TenantId);

public class GetMeQueryHandler : IRequestHandler<GetMeQuery, MeResponse>
{
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _userRepository;

    public GetMeQueryHandler(ICurrentUserService currentUser, IUserRepository userRepository)
    {
        _currentUser = currentUser;
        _userRepository = userRepository;
    }

    public async Task<MeResponse> Handle(GetMeQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId
            ?? throw new DomainException("No hay sesión activa.");

        var user = await _userRepository.GetByIdGlobalAsync(userId, cancellationToken)
            ?? throw new DomainException("El usuario de la sesión no existe.");

        return new MeResponse(user.Id, user.FullName, user.Email, user.Role.ToString(), user.TenantId);
    }
}
