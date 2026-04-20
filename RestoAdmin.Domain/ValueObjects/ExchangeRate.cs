using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Domain.ValueObjects;

public class ExchangeRate : IEquatable<ExchangeRate>
{
    public decimal UsdToCup { get; }
    public decimal EurToCup { get; }
    public DateTime LastUpdatedUtc { get; }

    private ExchangeRate(decimal usdToCup, decimal eurToCup, DateTime lastUpdatedUtc)
    {
        UsdToCup = usdToCup;
        EurToCup = eurToCup;
        LastUpdatedUtc = lastUpdatedUtc.Kind == DateTimeKind.Utc ? lastUpdatedUtc : lastUpdatedUtc.ToUniversalTime();
    }

    public static ExchangeRate Create(decimal usdToCup, decimal eurToCup)
    {
        if (usdToCup <= 0 || eurToCup <= 0)
            throw new DomainValidationException(nameof(usdToCup), "Las tasas de cambio deben ser positivas.");
        return new ExchangeRate(usdToCup, eurToCup, DateTime.UtcNow);
    }

    /// <summary>
    /// Convierte cualquier monto soportado a CUP (moneda base del sistema)
    /// </summary>
    /// <param name="amount">Monto a convertir</param>
    /// <param name="fromCurrency">Moneda de origen</param>
    /// <returns>Monto en CUP</returns>
    /// <exception cref="DomainException">Si la moneda no es soportada</exception>
    public Money ConvertToCup(decimal amount, Currency fromCurrency)
    {
        var rate = fromCurrency switch
        {
            Currency.USD => UsdToCup,
            Currency.EUR => EurToCup,
            Currency.CUP => 1m,
            _ => throw new DomainException($"Moneda no soportada: {fromCurrency}")
        };
        return Money.Create(amount * rate, Currency.CUP);
    }

    public bool Equals(ExchangeRate? other) =>
        other is not null && UsdToCup == other.UsdToCup && EurToCup == other.EurToCup;

    public override bool Equals(object? obj) => Equals(obj as ExchangeRate);

    public override int GetHashCode() => HashCode.Combine(UsdToCup, EurToCup);
}