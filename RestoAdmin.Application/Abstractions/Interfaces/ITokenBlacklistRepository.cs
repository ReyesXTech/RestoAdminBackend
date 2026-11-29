namespace RestoAdmin.Application.Abstractions.Interfaces;

public interface ITokenBlacklistRepository
{
    Task<bool> IsTokenRevokedAsync(string token, CancellationToken cancellationToken = default);
    Task RevokeTokenAsync(string token, DateTime expiresAtUtc, CancellationToken cancellationToken = default);
    Task CleanupExpiredAsync(CancellationToken cancellationToken = default);
}