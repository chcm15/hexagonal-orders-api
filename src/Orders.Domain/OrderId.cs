namespace Orders.Domain;

/// <summary>Strongly typed identifier, so an order id cannot be mixed up with any other Guid.</summary>
public readonly record struct OrderId(Guid Value)
{
    /// <summary>Version 7 Guids are ordered by time, which keeps database indexes compact.</summary>
    public static OrderId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
