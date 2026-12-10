using System.Globalization;

namespace Orders.Domain;

/// <summary>Number of units of an item. Always between <see cref="Min"/> and <see cref="Max"/>.</summary>
public readonly record struct Quantity
{
    public const int Min = 1;
    public const int Max = 99;

    private Quantity(int value) => Value = value;

    public int Value { get; }

    public static Quantity Of(int value) =>
        value is >= Min and <= Max
            ? new Quantity(value)
            : throw new DomainException("quantity.out_of_range", $"Quantidade deve ficar entre {Min} e {Max}.");

    public Quantity Add(Quantity other) => Of(Value + other.Value);

    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
