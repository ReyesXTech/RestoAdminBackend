using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Repositories;

public class CurrentExchangeRateRepository : ICurrentExchangeRateRepository
{
    private readonly ApplicationDbContext _context;

    public CurrentExchangeRateRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// La tasa del restaurante actual. El filtro global por TenantId hace el trabajo:
    /// ya no hay un Id fijo compartido por todos.
    /// </summary>
    public async Task<CurrentExchangeRate?> GetCurrentAsync(CancellationToken ct = default)
    {
        return await _context.CurrentExchangeRates
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task UpsertAsync(CurrentExchangeRate rate, CancellationToken ct = default)
    {
        // Consulta filtrada (no FindAsync): busca la tasa DE ESTE restaurante.
        var existing = await _context.CurrentExchangeRates.FirstOrDefaultAsync(ct);

        if (existing != null)
        {
            existing.UpdateRates(rate.Rates.UsdToCup, rate.Rates.EurToCup);
            _context.CurrentExchangeRates.Update(existing);
        }
        else
        {
            // El interceptor de sellado le pone el TenantId del contexto.
            _context.CurrentExchangeRates.Add(rate);
        }

        await _context.SaveChangesAsync(ct);
    }
}
