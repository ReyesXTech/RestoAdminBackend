using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Domain.ValueObjects;

public class Money : IEquatable<Money>
{
    public decimal Amount { get; }
    public string Currency { get; }

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    /// <summary>
    /// Default a CUP, solo acepta CUP, USD, EUR
    /// </summary>
    /// <param name="amount"></param>
    /// <param name="currency"></param>
    /// <returns></returns>
    /// <exception cref="DomainValidationException"></exception>
    public static Money Create(decimal amount, string currency = "CUP")
    {
        if (amount < 0) throw new DomainValidationException(nameof(amount), "El monto no puede ser negativo.");
        if (string.IsNullOrWhiteSpace(currency)) throw new DomainValidationException(nameof(currency), "La moneda es requerida.");

        var normalized = currency.ToUpperInvariant();
        if (normalized is not ("CUP" or "USD" or "EUR"))
            throw new DomainValidationException(nameof(currency), "Moneda no soportada. Use CUP, USD o EUR.");

        return new Money(Math.Round(amount, 2, MidpointRounding.AwayFromZero), normalized); //Garantiza solamente 2 cifras decimales
    }

    public Money Add(Money other)
    {
        if (Currency != other.Currency) throw new DomainException("No se pueden sumar monedas diferentes.");
        return Create(Amount + other.Amount, Currency);
    }

    public Money Multiply(decimal factor) => Create(Amount * factor, Currency);

    public bool Equals(Money? other) => other is not null && Amount == other.Amount && Currency == other.Currency;
    public override bool Equals(object? obj) => Equals(obj as Money);
    public override int GetHashCode() => HashCode.Combine(Amount, Currency);
    public override string ToString() => $"{Amount:N2} {Currency}";
}