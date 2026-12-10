using Orders.Domain;

namespace Orders.Adapters.Persistence.Postgres;

/// <summary>Table row for an order. Persistence model only: the domain never sees it.</summary>
public sealed class OrderRecord
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    public OrderStatus Status { get; set; }

    public string? PaymentTransactionId { get; set; }

    public string? PaymentIdempotencyKey { get; set; }

    public string? CancellationReason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public int Version { get; set; }

    public List<OrderItemRecord> Items { get; set; } = [];
}

public sealed class OrderItemRecord
{
    public Guid OrderId { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public long UnitPriceCents { get; set; }

    public int Quantity { get; set; }

    /// <summary>Keeps the order in which items were added.</summary>
    public int Position { get; set; }
}

internal static class OrderRecordMapping
{
    public static OrderSnapshot ToSnapshot(this OrderRecord record) => new(
        record.Id,
        record.CustomerId,
        record.Status,
        record.Items
            .OrderBy(i => i.Position)
            .Select(i => new OrderItemSnapshot(i.Sku, i.Description, i.UnitPriceCents, i.Quantity))
            .ToArray(),
        record.PaymentTransactionId,
        record.PaymentIdempotencyKey,
        record.CancellationReason,
        record.CreatedAt,
        record.UpdatedAt,
        record.Version);

    /// <summary>Copies the snapshot into a tracked row, updating, adding and removing item rows as needed.</summary>
    public static void CopyFrom(this OrderRecord record, OrderSnapshot snapshot, int version)
    {
        record.CustomerId = snapshot.CustomerId;
        record.Status = snapshot.Status;
        record.PaymentTransactionId = snapshot.PaymentTransactionId;
        record.PaymentIdempotencyKey = snapshot.PaymentIdempotencyKey;
        record.CancellationReason = snapshot.CancellationReason;
        record.CreatedAt = snapshot.CreatedAt;
        record.UpdatedAt = snapshot.UpdatedAt;
        record.Version = version;

        var wantedSkus = snapshot.Items.Select(i => i.Sku).ToHashSet();
        record.Items.RemoveAll(i => !wantedSkus.Contains(i.Sku));

        for (var position = 0; position < snapshot.Items.Count; position++)
        {
            var item = snapshot.Items[position];
            var row = record.Items.Find(i => i.Sku == item.Sku);
            if (row is null)
            {
                row = new OrderItemRecord { OrderId = record.Id, Sku = item.Sku };
                record.Items.Add(row);
            }

            row.Description = item.Description;
            row.UnitPriceCents = item.UnitPriceCents;
            row.Quantity = item.Quantity;
            row.Position = position;
        }
    }
}
