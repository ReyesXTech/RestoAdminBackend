using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Repositories;

public class CurrentExchangeRateRepository : ICurrentExchangeRateRepository
{
    private readonly ApplicationDbContext _context;
    // Id fijo para el singleton lógico
    private static readonly Guid SingletonId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    public CurrentExchangeRateRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CurrentExchangeRate?> GetCurrentAsync(CancellationToken ct = default)
    {
        // Siempre consultar el registro con Id fijo
        return await _context.CurrentExchangeRates
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == SingletonId, ct);
    }

   public async Task UpsertAsync(CurrentExchangeRate rate, CancellationToken ct = default)
{
    // Verificar si ya existe el registro singleton
    var existing = await _context.CurrentExchangeRates.FindAsync([SingletonId], ct);

    if (existing != null)
    {
        // Actualizar el existente con los nuevos valores
        existing.UpdateRates(rate.Rates.UsdToCup, rate.Rates.EurToCup);
        _context.CurrentExchangeRates.Update(existing);
    }
    else
    {
        // Insertar nuevo registro con el Id fijo usando el ChangeTracker de EF
        var entry = _context.CurrentExchangeRates.Add(rate);
        entry.Property(nameof(CurrentExchangeRate.Id)).CurrentValue = SingletonId;
    }

    await _context.SaveChangesAsync(ct);
}
}