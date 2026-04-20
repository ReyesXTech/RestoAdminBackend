using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly ApplicationDbContext _context;

    public ProductRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<PagedResult<Product>> GetPagedAsync(
        int page,
        int pageSize,
        string? searchTerm,
        ProductCategory? category,
        bool? isActive,
        CancellationToken ct = default)
    {
        var query = _context.Products.AsNoTracking().AsQueryable();

        // Búsqueda por nombre o descripción (insensible a mayúsculas/minúsculas)
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            // Usamos ILike para PostgreSQL (equivale a LIKE pero insensible a mayúsculas)
            query = query.Where(p =>
                EF.Functions.ILike(p.Name, $"%{searchTerm}%") ||
                EF.Functions.ILike(p.Description, $"%{searchTerm}%"));
        }

        if (category.HasValue)
            query = query.Where(p => p.Category == category.Value);
        if (isActive.HasValue)
            query = query.Where(p => p.IsActive == isActive.Value);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<Product>(items, totalCount, page, pageSize);
    }

    public async Task<Product?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Name.ToLower() == name.ToLower(), cancellationToken);
    }

    public async Task<Guid> CreateAsync(Product product, CancellationToken ct = default)
    {
        await _context.Products.AddAsync(product, ct);
        await _context.SaveChangesAsync(ct);
        return product.Id;
    }

    public async Task UpdateAsync(Product product, CancellationToken ct = default)
    {
        _context.Products.Update(product);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var product = await _context.Products.FindAsync([id], ct);
        if (product != null)
        {
            _context.Products.Remove(product);
            await _context.SaveChangesAsync(ct);
        }
    }
}