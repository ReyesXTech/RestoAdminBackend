using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Repositories;

public class AuthAuditLogRepository : IAuthAuditLogRepository
{
    private readonly ApplicationDbContext _context;

    public AuthAuditLogRepository(ApplicationDbContext context) => _context = context;

    public async Task AddAsync(AuthAuditLog log, CancellationToken ct = default)
    {
        await _context.AuthAuditLogs.AddAsync(log, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AuthAuditLog>> GetLatestAsync(Guid? tenantId, int take, CancellationToken ct = default)
    {
        var query = _context.AuthAuditLogs.AsNoTracking();

        if (tenantId.HasValue)
            query = query.Where(x => x.TenantId == tenantId.Value);

        return await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(Math.Clamp(take, 1, 500))
            .ToListAsync(ct);
    }
}
