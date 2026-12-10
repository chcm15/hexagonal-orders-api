using Orders.Domain;

namespace Orders.Application.UseCases;

/// <summary>Read model returned by the use cases. Money goes out as integer cents.</summary>
public sealed record OrderView(
    Guid Id,
    Guid CustomerId,
    OrderStatus Status,
    IReadOnlyList<OrderItemView> Items,
    long TotalCents,
    string? PaymentTransactionId,
    string? CancellationReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int Version)
{
    public static OrderView From(Order order) => new(
        order.Id.Value,
        order.CustomerId,
        order.Status,
        order.Items
            .Select(i => new OrderItemView(i.Sku.Value, i.Description, i.UnitPrice.Cents, i.Quantity.Value, i.Total.Cents))
            .ToArray(),
        order.Total.Cents,
        order.PaymentTransactionId,
        order.CancellationReason,
        order.CreatedAt,
        order.UpdatedAt,
        order.Version);
}

public sealed record OrderItemView(string Sku, string Description, long UnitPriceCents, int Quantity, long TotalCents);
