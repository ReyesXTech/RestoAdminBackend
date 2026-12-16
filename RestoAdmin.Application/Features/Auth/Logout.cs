using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Security;

namespace RestoAdmin.Application.Features.Auth;

/// <summary>Revoca el refresh token de la sesión que se está cerrando.</summary>
public record LogoutCommand(string? RefreshToken) : IRequest, ISensitiveRequest;

public class LogoutCommandHandler : IRequestHandler<LogoutCommand>
{
    private readonly IRefreshTokenRepository _refreshTokens;

    public LogoutCommandHandler(IRefreshTokenRepository refreshTokens) => _refreshTokens = refreshTokens;

    public async Task Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return;

        var hash = SecureToken.Hash(request.RefreshToken);
        var stored = await _refreshTokens.GetByHashAsync(hash, cancellationToken);

        if (stored is null || !stored.IsActive)
            return;

        stored.Revoke();
        await _refreshTokens.SaveChangesAsync(cancellationToken);
    }
}
