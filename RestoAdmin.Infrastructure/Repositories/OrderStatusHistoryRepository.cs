using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Repositories;

public class OrderStatusHistoryRepository : IOrderStatusHistoryRepository
{
    private readonly ApplicationDbContext _context;

    public OrderStatusHistoryRepository(ApplicationDbContext context) => _context = context;

    public async Task AddAsync(OrderStatusHistory entry, CancellationToken ct = default)
    {
        await _context.OrderStatusHistory.AddAsync(entry, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<OrderStatusHistory>> GetByOrderAsync(Guid orderId, CancellationToken ct = default)
    {
        return await _context.OrderStatusHistory
            .AsNoTracking()
            .Where(h => h.OrderId == orderId)
            .OrderBy(h => h.CreatedAtUtc)
            .ToListAsync(ct);
    }
}
