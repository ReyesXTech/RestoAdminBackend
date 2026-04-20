using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Application.Features.Order;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Infrastructure.Persistence;
using RestoAdmin.Infrastructure.Services;

namespace RestoAdmin.Infrastructure.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly ApplicationDbContext _context;
    private readonly IDateTimeProvider _dateTimeProvider;

    public OrderRepository(ApplicationDbContext context, IDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, ct);
    }

    public async Task<PagedResult<OrderListItemDto>> GetOrdersAsync(
    int page,
    int pageSize,
    DateTime? fromDate,
    DateTime? toDate,
    string? searchTerm,
    OrderStatus? status,
    bool? onlyTodayPendingReady = null,
    CancellationToken ct = default)
    {
        var query = _context.Orders.AsNoTracking().AsQueryable();

        if (fromDate.HasValue)
            query = query.Where(o => o.OrderTimeUtc >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(o => o.OrderTimeUtc < toDate.Value.AddDays(1));
        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        if (onlyTodayPendingReady == true)
        {
            var today = DateTime.UtcNow.Date;
            query = query.Where(o => (o.Status == OrderStatus.Pending || o.Status == OrderStatus.Ready) &&
                                     o.OrderTimeUtc >= today && o.OrderTimeUtc < today.AddDays(1));
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(o =>
                EF.Functions.ILike(o.ClientName, $"%{searchTerm}%") ||
                EF.Functions.ILike(o.Phone.Value, $"%{searchTerm}%"));
        }

        var totalCount = await query.CountAsync(ct);

        // ✅ Ordenación condicional
        IOrderedQueryable<Order> orderedQuery;
        if (onlyTodayPendingReady == true)
        {
            orderedQuery = query.OrderBy(o => o.DesiredDeliveryTimeUtc);
        }
        else
        {
            orderedQuery = query.OrderByDescending(o => o.OrderTimeUtc);
        }

        var items = await orderedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderListItemDto
            {
                Id = o.Id,
                ClientName = o.ClientName,
                Phone = o.Phone.Value,
                DeliveryAddress = o.DeliveryAddress.ToString(),
                Items = o.Items.Select(i => new OrderItemDto(
                    i.ProductId,
                    i.ProductName,
                    i.Quantity,
                    i.UnitPrice.Amount,
                    i.UnitPrice.Currency,
                    i.CalculateSubtotal().Amount,
                    i.CalculateSubtotal().Currency
                )).ToList(),
                TotalAmount = o.Total.Amount,
                TotalCurrency = o.Total.Currency,
                Status = o.Status,
                OrderTimeUtc = o.OrderTimeUtc,
                DesiredDeliveryTimeUtc = o.DesiredDeliveryTimeUtc,
                ReadyTimeUtc = o.ReadyTimeUtc,
                CanceledTimeUtc = o.CanceledTimeUtc
            })
            .ToListAsync(ct);

        return new PagedResult<OrderListItemDto>(items, totalCount, page, pageSize);
    }

    public async Task<Guid> CreateAsync(Order order, CancellationToken ct = default)
    {
        await _context.Orders.AddAsync(order, ct);
        await _context.SaveChangesAsync(ct);
        return order.Id;
    }

    public async Task UpdateAsync(Order order, CancellationToken ct = default)
    {
        _context.Orders.Update(order);
        await _context.SaveChangesAsync(ct);
    }
}