using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly ApplicationDbContext _context;

    public OrderRepository(ApplicationDbContext context)
    {
        _context = context;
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
        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(o => o.ClientName.Contains(searchTerm) || o.Id.ToString().Contains(searchTerm));
        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        if (onlyTodayPendingReady == true)
        {
            var today = DateTime.UtcNow.Date;
            query = query.Where(o => (o.Status == OrderStatus.Pending || o.Status == OrderStatus.Ready) &&
                                     o.OrderTimeUtc >= today && o.OrderTimeUtc < today.AddDays(1));
        }

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(o => o.OrderTimeUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderListItemDto
            {
                Id = o.Id,
                ClientName = o.ClientName,
                Phone = o.Phone.Value,
                //Concatenando la dirección en un formato legible, teniendo en cuenta que hay campos que son opcionales
                FormattedAddress = o.DeliveryAddress.MainStreet + " #" + o.DeliveryAddress.HouseNumber + (o.DeliveryAddress.ApartmentNumber != null ? ", Apto #" + o.DeliveryAddress.ApartmentNumber : "") + ", " + o.DeliveryAddress.Street1 + " / " 
                + (o.DeliveryAddress.Street2 ?? "") + ", " + o.DeliveryAddress.Municipality + o.DeliveryAddress.City + (o.DeliveryAddress.AdditionalInfo != null ? ", " + o.DeliveryAddress.AdditionalInfo : ""),
                TotalAmount = o.Total.Amount,
                Status = o.Status,
                OrderTimeUtc = o.OrderTimeUtc,
                DesiredDeliveryTimeUtc = o.DesiredDeliveryTimeUtc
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