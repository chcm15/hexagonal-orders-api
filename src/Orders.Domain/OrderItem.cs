namespace Orders.Domain;

/// <summary>A line of the order. It only changes through the <see cref="Order"/> aggregate and is identified by its SKU.</summary>
public sealed class OrderItem
{
    public const int MaxDescriptionLength = 120;

    internal OrderItem(Sku sku, string description, Money unitPrice, Quantity quantity)
    {
        Sku = sku;
        Description = description;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public Sku Sku { get; }

    public string Description { get; }

    public Money UnitPrice { get; }

    public Quantity Quantity { get; private set; }

    public Money Total => UnitPrice * Quantity;

    internal void Increase(Quantity extra) => Quantity = Quantity.Add(extra);
}
