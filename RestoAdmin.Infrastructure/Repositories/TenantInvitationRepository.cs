using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Repositories;

public class TenantInvitationRepository : ITenantInvitationRepository
{
    private readonly ApplicationDbContext _context;

    public TenantInvitationRepository(ApplicationDbContext context) => _context = context;

    public async Task CreateAsync(TenantInvitation invitation, CancellationToken ct = default)
    {
        await _context.TenantInvitations.AddAsync(invitation, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<TenantInvitation?> GetByHashAsync(string tokenHash, CancellationToken ct = default)
    {
        return await _context.TenantInvitations
            .FirstOrDefaultAsync(i => i.TokenHash == tokenHash, ct);
    }

    public async Task InvalidatePendingAsync(Guid tenantId, string email, CancellationToken ct = default)
    {
        var normalized = User.NormalizeEmail(email);
        var pending = await _context.TenantInvitations
            .Where(i => i.TenantId == tenantId && i.Email == normalized && i.AcceptedAtUtc == null)
            .ToListAsync(ct);

        foreach (var invitation in pending)
            invitation.MarkAccepted(); // queda inutilizable

        if (pending.Count > 0)
            await _context.SaveChangesAsync(ct);
    }

    public async Task<bool> HasPendingAsync(Guid tenantId, string email, CancellationToken ct = default)
    {
        var normalized = User.NormalizeEmail(email);
        return await _context.TenantInvitations
            .AnyAsync(i => i.TenantId == tenantId && i.Email == normalized
                           && i.AcceptedAtUtc == null && i.ExpiresAtUtc > DateTime.UtcNow, ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
}
