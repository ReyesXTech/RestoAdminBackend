using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.ValueObjects;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Infrastructure.Persistence;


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
            query = query.Where(o => o.CreationAtUtc >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(o => o.CreationAtUtc < toDate.Value.AddDays(1));
        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        if (onlyTodayPendingReady == true)
        {
            // Obtener la fecha actual en hora local de Cuba
            var todayLocal = _dateTimeProvider.LocalNow.Date;

            // Convertir el inicio y fin del día local a UTC
            var startUtc = _dateTimeProvider.ConvertLocalToUtc(todayLocal);
            var endUtc = startUtc.AddDays(1);

            query = query.Where(o => (o.Status == OrderStatus.Pendiente || o.Status == OrderStatus.Listo) &&
                                     o.CreationAtUtc >= startUtc && o.CreationAtUtc < endUtc);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            // El teléfono se guarda en E.164 ("+5350000000"), pero la UI lo muestra
            // con espacios ("+53 5 0000000"). Para buscar por teléfono comparamos
            // solo dígitos; nombre y dirección siguen usando el término original.
            var phoneDigits = new string(searchTerm.Where(char.IsDigit).ToArray());
            var phoneCandidate = new string(searchTerm
                .Where(c => c != '+' && c != '-' && c != '(' && c != ')' && !char.IsWhiteSpace(c))
                .ToArray());
            var hasPhoneSearch = phoneDigits.Length >= 4
                && phoneCandidate.Length > 0
                && phoneCandidate.All(char.IsDigit);

            query = query.Where(o =>
                EF.Functions.ILike(o.ClientName, $"%{searchTerm}%") ||
                (hasPhoneSearch && EF.Functions.ILike(o.Phone.Value, $"%{phoneDigits}%")) ||
                EF.Functions.ILike(o.DeliveryAddress.City, $"%{searchTerm}%") ||
                EF.Functions.ILike(o.DeliveryAddress.Municipality, $"%{searchTerm}%") ||
                EF.Functions.ILike(o.DeliveryAddress.Street, $"%{searchTerm}%") ||
                EF.Functions.ILike(o.DeliveryAddress.AdditionalInfo, $"%{searchTerm}%"));
        }

        var totalCount = await query.CountAsync(ct);

        // ✅ Ordenación condicional
        IOrderedQueryable<Order> orderedQuery;
        if (onlyTodayPendingReady == true)
        {
            orderedQuery = query.OrderBy(o => o.DesiredDeliveryAtUtc);
        }
        else
        {
            orderedQuery = query.OrderByDescending(o => o.CreationAtUtc);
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
                DeliveryZoneName = o.DeliveryZoneName,
                DeliveryFeeAmount = o.DeliveryFee != null ? o.DeliveryFee.Amount : null,
                DeliveryFeeCurrency = o.DeliveryFee != null ? o.DeliveryFee.Currency : null,
                DeliveryFeeOwner = o.DeliveryFeeOwner,
                RestaurantPaymentAmount = o.RestaurantPayment != null ? o.RestaurantPayment.Amount : o.Total.Amount,
                RestaurantPaymentCurrency = o.RestaurantPayment != null ? o.RestaurantPayment.Currency : o.Total.Currency,
                Status = o.Status,
                // Convertir de UTC a local
                CreationAtLocalTime = _dateTimeProvider.ConvertToLocal(o.CreationAtUtc),
                DesiredDeliveryTimeAtLocal = _dateTimeProvider.ConvertToLocal(o.DesiredDeliveryAtUtc),
                ReadyTimeAtLocal = o.ReadyAtUtc.HasValue ? _dateTimeProvider.ConvertToLocal(o.ReadyAtUtc.Value) : null,
                CanceledTimeAtLocal = o.CanceledAtUtc.HasValue ? _dateTimeProvider.ConvertToLocal(o.CanceledAtUtc.Value) : null
            })
            .ToListAsync(ct);

        // Formateamos el teléfono para visualización
        foreach (var item in items)
        {
            item.Phone = PhoneNumber.FormatForDisplay(item.Phone);
        }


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

    public async Task<List<Order>> GetOrdersForDateRangeAndStatus(
    DateTime startUtc, DateTime endUtc, OrderStatus status, CancellationToken ct)
    {
        return await _context.Orders
            .Include(o => o.Items) // necesario si Cancel() no usa items, pero por si acaso
            .Where(o => o.CreationAtUtc >= startUtc
                       && o.CreationAtUtc < endUtc
                       && o.Status == status)
            .ToListAsync(ct);
    }

    public async Task<List<Order>> GetForPeriodAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.CreationAtUtc >= fromUtc && o.CreationAtUtc < toUtc)
            .ToListAsync(ct);
    }
}