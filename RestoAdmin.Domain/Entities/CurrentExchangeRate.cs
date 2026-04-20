// Domain/Entities/CurrentExchangeRate.cs
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Domain.Entities;

public class CurrentExchangeRate : BaseEntity
{
    // 🔒 Singleton lógico: siempre un solo registro activo
    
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