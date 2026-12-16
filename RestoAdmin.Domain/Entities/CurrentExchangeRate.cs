// Domain/Entities/CurrentExchangeRate.cs
using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Domain.Entities;

public class CurrentExchangeRate : BaseEntity, ITenantEntity
{
    // 🔒 Un registro activo POR TENANT (antes era un singleton global con Id fijo;
    // con dos restaurantes eso compartía la tasa de cambio entre ambos).

    public Guid TenantId { get; set; }
    public ExchangeRate Rates { get; private set; } = null!; // ← Contiene el ValueObject

    private CurrentExchangeRate() { } // Para EF Core

    public static CurrentExchangeRate Create(decimal usdToCup, decimal eurToCup)
    {
        var rates = ExchangeRate.Create(usdToCup, eurToCup);
        return new CurrentExchangeRate { Rates = rates };
    }

    public void UpdateRates(decimal usdToCup, decimal eurToCup)
    {
        Rates = ExchangeRate.Create(usdToCup, eurToCup);
    }

    // 🔥 Delegación opcional para comodidad
    public Money ConvertToCup(decimal amount, Currency fromCurrency) 
        => Rates.ConvertToCup(amount, fromCurrency);
}