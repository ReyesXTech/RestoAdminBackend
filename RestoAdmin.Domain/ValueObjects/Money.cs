using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Domain.ValueObjects;

public class Money : IEquatable<Money>
{
    public decimal Amount { get; }
    public Currency Currency { get; }

    private Money(decimal amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
    }

    /// <summary>
    /// Crea una instancia de Money con la moneda especificada.
    /// </summary>
    /// <param name="amount">Monto (se redondea a 2 decimales)</param>
    /// <param name="currency">Moneda (por defecto CUP)</param>
    /// <exception cref="DomainValidationException">Si el monto es negativo</exception>
    public static Money Create(decimal amount, Currency currency = Currency.CUP)
    {
        if (amount < 0)
            throw new DomainValidationException(nameof(amount), "El monto no puede ser negativo.");

        if (!Enum.IsDefined(typeof(Currency), currency))
            throw new DomainValidationException(nameof(currency), "Moneda no soportada.");

        return new Money(Math.Round(amount, 2, MidpointRounding.AwayFromZero), currency);
    }

    /// <summary>
    /// Sobrecarga que permite crear Money desde un código de moneda como string.
    /// Útil para datos de entrada externos (API, comandos).
    /// </summary>
    public static Money FromString(decimal amount, string currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
            throw new DomainValidationException(nameof(currencyCode), "El código de moneda es requerido.");

        if (!Enum.TryParse<Currency>(currencyCode, true, out var currency))
            throw new DomainValidationException(nameof(currencyCode), $"Código de moneda inválido: {currencyCode}. Use CUP, USD o EUR.");

        return Create(amount, currency);
    }

    public Money Add(Money other)
    {
        if (Currency != other.Currency)
            throw new DomainException("No se pueden sumar monedas diferentes.");
        return Create(Amount + other.Amount, Currency);
    }

    public Money Multiply(decimal factor) => Create(Amount * factor, Currency);

    public bool Equals(Money? other) => other is not null && Amount == other.Amount && Currency == other.Currency;
    public override bool Equals(object? obj) => Equals(obj as Money);
    public override int GetHashCode() => HashCode.Combine(Amount, Currency);
    public override string ToString() => $"{Amount:N2} {Currency}";
}