namespace Orders.Domain.Tests;

public sealed class MoneyTests
{
    [Fact]
    public void Negative_amount_is_rejected()
    {
        var error = Assert.Throws<DomainException>(() => Money.FromCents(-1));
        Assert.Equal("money.negative", error.Code);
    }

    [Fact]
    public void Arithmetic_is_exact_because_it_uses_cents()
    {
        // 0.1 * 3 is 0.30000000000000004 in floating point; in cents it is just 30.
        var total = Money.FromCents(10) * Quantity.Of(3);

        Assert.Equal(Money.FromCents(30), total);
        Assert.Equal(Money.FromCents(45), total + Money.FromCents(15));
    }

    [Theory]
    [InlineData(0, "R$ 0,00")]
    [InlineData(5, "R$ 0,05")]
    [InlineData(4590, "R$ 45,90")]
    [InlineData(123456, "R$ 1.234,56")]
    [InlineData(100000000, "R$ 1.000.000,00")]
    public void Formats_as_brazilian_real(long cents, string expected) =>
        Assert.Equal(expected, Money.FromCents(cents).ToString());

    [Fact]
    public void Overflow_is_detected_instead_of_wrapping_around() =>
        Assert.Throws<OverflowException>(() => Money.FromCents(long.MaxValue) + Money.FromCents(1));
}

public sealed class QuantityTests
{
    [Theory]
    [InlineData(Quantity.Min)]
    [InlineData(Quantity.Max)]
    public void Accepts_values_inside_the_range(int value) => Assert.Equal(value, Quantity.Of(value).Value);

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(Quantity.Max + 1)]
    public void Rejects_values_outside_the_range(int value)
    {
        var error = Assert.Throws<DomainException>(() => Quantity.Of(value));
        Assert.Equal("quantity.out_of_range", error.Code);
    }

    [Fact]
    public void Sum_cannot_exceed_the_maximum() =>
        Assert.Throws<DomainException>(() => Quantity.Of(60).Add(Quantity.Of(40)));
}

public sealed class SkuTests
{
    [Fact]
    public void Is_normalized_to_upper_case() => Assert.Equal(Sku.From("caneca-300"), Sku.From(" CANECA-300 "));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("com espaço")]
    [InlineData("-COMECA-COM-HIFEN")]
    [InlineData("ÇÃO-123")]
    [InlineData("A23456789012345678901234567890123")]
    public void Rejects_invalid_values(string? value)
    {
        var error = Assert.Throws<DomainException>(() => Sku.From(value));
        Assert.Equal("sku.invalid", error.Code);
    }
}
