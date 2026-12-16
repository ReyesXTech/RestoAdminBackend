using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Repositories;

public class TenantRequestRepository : ITenantRequestRepository
{
    private readonly ApplicationDbContext _context;

    public TenantRequestRepository(ApplicationDbContext context) => _context = context;

    public async Task CreateAsync(TenantRequest request, CancellationToken ct = default)
    {
        await _context.TenantRequests.AddAsync(request, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<TenantRequest?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _context.TenantRequests.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<TenantRequest>> GetAllAsync(CancellationToken ct = default)
        => await _context.TenantRequests
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(ct);

    public async Task SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);
}
