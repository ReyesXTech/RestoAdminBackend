using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Abstractions.Interfaces;

public interface ICurrentExchangeRateRepository
{
    Task<CurrentExchangeRate?> GetCurrentAsync(CancellationToken ct = default);
    Task UpsertAsync(CurrentExchangeRate rate, CancellationToken ct = default);
}