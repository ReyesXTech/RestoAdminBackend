using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Repositories;

public class TenantApiKeyRepository : ITenantApiKeyRepository
{
    private readonly ApplicationDbContext _context;

    public TenantApiKeyRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TenantApiKey?> FindActiveByHashAsync(string keyHash, CancellationToken ct = default)
    {
        // IgnoreQueryFilters a propósito: esta consulta ocurre antes de saber el
        // tenant (la propia clave es la que lo determina). No es una fuga: el
        // resultado solo se usa para construir el ticket de autenticación.
        return await _context.TenantApiKeys
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.KeyHash == keyHash && k.IsActive, ct);
    }

    public Task<bool> ExistsAsync(Guid tenantId, string keyHash, CancellationToken ct = default)
    {
        return _context.TenantApiKeys
            .IgnoreQueryFilters()
            .AnyAsync(k => k.TenantId == tenantId && k.KeyHash == keyHash, ct);
    }

    public async Task<List<TenantApiKey>> GetByTenantAsync(Guid tenantId, CancellationToken ct = default)
    {
        return await _context.TenantApiKeys
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(k => k.TenantId == tenantId)
            .OrderBy(k => k.Name)
            .ToListAsync(ct);
    }

    public async Task AddAsync(TenantApiKey apiKey, CancellationToken ct = default)
    {
        await _context.TenantApiKeys.AddAsync(apiKey, ct);
        await _context.SaveChangesAsync(ct);
    }
}
