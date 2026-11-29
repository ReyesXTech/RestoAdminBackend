using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Repositories;

public class TokenBlacklistRepository : ITokenBlacklistRepository
{
    private readonly ApplicationDbContext _context;

    public TokenBlacklistRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> IsTokenRevokedAsync(string token, CancellationToken cancellationToken = default)
    {
        return await _context.Set<TokenBlacklist>()
            .AnyAsync(t => t.Token == token, cancellationToken);
    }

    public async Task RevokeTokenAsync(string token, DateTime expiresAtUtc, CancellationToken cancellationToken = default)
    {
        var blacklistEntry = new TokenBlacklist(token, expiresAtUtc);
        await _context.Set<TokenBlacklist>().AddAsync(blacklistEntry, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task CleanupExpiredAsync(CancellationToken cancellationToken = default)
    {
        var expired = await _context.Set<TokenBlacklist>()
            .Where(t => t.ExpiresAtUtc < DateTime.UtcNow)
            .ToListAsync(cancellationToken);

        if (expired.Any())
        {
            _context.Set<TokenBlacklist>().RemoveRange(expired);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}