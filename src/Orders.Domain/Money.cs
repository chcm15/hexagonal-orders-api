using System.Globalization;

namespace Orders.Domain;

/// <summary>
/// Amount in Brazilian reais (BRL) stored as integer cents. Floating point is never used,
/// so sums and multiplications are exact.
/// </summary>
public readonly record struct Money
{
    public const string Currency = "BRL";

    private Money(long cents) => Cents = cents;

    public long Cents { get; }

    public static Money Zero => default;

    public static Money FromCents(long cents) =>
        cents >= 0
            ? new Money(cents)
            : throw new DomainException("money.negative", "Valor em dinheiro não pode ser negativo.");

    public static Money operator +(Money left, Money right) => new(checked(left.Cents + right.Cents));

    public static Money operator *(Money unitPrice, Quantity quantity) => new(checked(unitPrice.Cents * quantity.Value));

    /// <summary>Formats as Brazilian currency, e.g. "R$ 1.234,56", regardless of the host culture.</summary>
    public override string ToString()
    {
        var reais = (Cents / 100).ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
        var cents = (Cents % 100).ToString("00", CultureInfo.InvariantCulture);
        return $"R$ {reais},{cents}";
    }
}
