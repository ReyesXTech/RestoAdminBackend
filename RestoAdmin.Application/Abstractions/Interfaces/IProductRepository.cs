using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Application.Abstractions.Interfaces;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Product?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    
    Task<PagedResult<Product>> GetPagedAsync(
        int page,
        int pageSize,
        string? searchTerm,
        ProductCategory? category,
        bool? isActive,
        CancellationToken ct = default);
    
    Task<Guid> CreateAsync(Product product, CancellationToken ct = default);
    Task UpdateAsync(Product product, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}