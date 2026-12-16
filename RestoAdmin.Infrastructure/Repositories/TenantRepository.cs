using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Repositories;

public class TenantRepository : ITenantRepository
{
    private readonly ApplicationDbContext _context;

    public TenantRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<Tenant?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _context.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<Tenant?> GetBySlugAsync(string slug, CancellationToken ct = default) =>
        _context.Tenants.FirstOrDefaultAsync(t => t.Slug == slug, ct);

    public async Task<IReadOnlyList<Tenant>> GetAllAsync(CancellationToken ct = default) =>
        await _context.Tenants.AsNoTracking().OrderBy(t => t.Name).ToListAsync(ct);

    public async Task<Guid?> GetIdBySlugAsync(string slug, CancellationToken ct = default)
    {
        var id = await _context.Tenants
            .Where(t => t.Slug == slug)
            .Select(t => (Guid?)t.Id)
            .FirstOrDefaultAsync(ct);

        return id;
    }

    public Task<bool> SlugExistsAsync(string slug, CancellationToken ct = default) =>
        _context.Tenants.AnyAsync(t => t.Slug == slug, ct);

    public async Task AddAsync(Tenant tenant, CancellationToken ct = default)
    {
        await _context.Tenants.AddAsync(tenant, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Tenant tenant, CancellationToken ct = default)
    {
        _context.Tenants.Update(tenant);
        await _context.SaveChangesAsync(ct);
    }
}
