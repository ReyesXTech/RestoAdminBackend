using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Exceptions;
using RestoAdmin.Application.Common.Models;

namespace RestoAdmin.Application.Common.Security;

/// <summary>
/// Comprueba si el usuario actual es el propietario de la plataforma.
///
/// No se usa un rol nuevo a propósito: el rol "Owner" del enum es el dueño de
/// UN restaurante. El dueño del SaaS es una persona concreta, identificada por
/// su email en la configuración (Platform:OwnerEmail).
/// </summary>
public class PlatformOwnerGuard
{
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _users;
    private readonly PlatformSettings _settings;

    public PlatformOwnerGuard(
        ICurrentUserService currentUser,
        IUserRepository users,
        PlatformSettings settings)
    {
        _currentUser = currentUser;
        _users = users;
        _settings = settings;
    }

    public async Task<bool> IsOwnerAsync(CancellationToken ct = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            return false;

        if (string.IsNullOrWhiteSpace(_settings.OwnerEmail))
            return false;

        var user = await _users.GetByIdGlobalAsync(_currentUser.UserId.Value, ct);
        return user is not null
            && !string.IsNullOrWhiteSpace(user.Email)
            && string.Equals(user.Email, _settings.OwnerEmail.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public async Task EnsureOwnerAsync(CancellationToken ct = default)
    {
        if (!await IsOwnerAsync(ct))
            throw new ForbiddenException("Solo el propietario de la plataforma puede gestionar las solicitudes.");
    }
}
