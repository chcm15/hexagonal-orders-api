namespace Orders.Domain;

/// <summary>
/// Plain data copy of an order. Persistence adapters store it and rebuild the aggregate from it,
/// so the domain classes never need to know about databases or serializers.
/// </summary>
public sealed record OrderSnapshot(
    Guid Id,
    Guid CustomerId,
    OrderStatus Status,
    IReadOnlyList<OrderItemSnapshot> Items,
    string? PaymentTransactionId,
    string? PaymentIdempotencyKey,
    string? CancellationReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int Version);

public sealed record OrderItemSnapshot(string Sku, string Description, long UnitPriceCents, int Quantity);
