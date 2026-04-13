using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Repositories;

public class DraftOrderRepository : IDraftOrderRepository
{
    private readonly ApplicationDbContext _context;

    public DraftOrderRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DraftOrder?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.DraftOrders
            .Include(d => d.Items)
            .FirstOrDefaultAsync(d => d.Id == id, ct);
    }

    public async Task<Guid> CreateAsync(DraftOrder draft, CancellationToken ct = default)
    {
        _context.DraftOrders.Add(draft);
        await _context.SaveChangesAsync(ct);
        return draft.Id;
    }

    public async Task UpdateAsync(DraftOrder draft, CancellationToken ct = default)
    {
        _context.Entry(draft).State = EntityState.Modified;
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var draft = await _context.DraftOrders.FindAsync(new object[] { id }, ct);
        if (draft != null)
        {
            _context.DraftOrders.Remove(draft);
            await _context.SaveChangesAsync(ct);
        }
    }

    public async Task<IReadOnlyList<DraftOrder>> GetExpiredAsync(DateTime olderThan, CancellationToken ct = default)
    {
        return await _context.DraftOrders
            .Where(d => d.CreatedAtUtc < olderThan)
            .ToListAsync(ct);
    }
}