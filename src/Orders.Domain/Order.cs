namespace Orders.Domain;

/// <summary>
/// Order aggregate root. Every change goes through its methods, which enforce the invariants and the
/// status machine: Draft, Confirmed, Paid, Shipped, with Cancelled reachable only before shipping.
/// </summary>
public sealed class Order : AggregateRoot
{
    public const int MaxItems = 10;
    public const int MaxCancellationReasonLength = 200;

    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Draft] = [OrderStatus.Confirmed, OrderStatus.Cancelled],
        [OrderStatus.Confirmed] = [OrderStatus.Paid, OrderStatus.Cancelled],
        [OrderStatus.Paid] = [OrderStatus.Shipped, OrderStatus.Cancelled],
        [OrderStatus.Shipped] = [],
        [OrderStatus.Cancelled] = [],
    };

    private readonly List<OrderItem> _items = [];

    private Order(OrderId id, Guid customerId, DateTimeOffset createdAt)
    {
        Id = id;
        CustomerId = customerId;
        Status = OrderStatus.Draft;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public OrderId Id { get; }

    public Guid CustomerId { get; }

    public OrderStatus Status { get; private set; }

    public IReadOnlyList<OrderItem> Items => _items;

    public Money Total => _items.Aggregate(Money.Zero, (sum, item) => sum + item.Total);

    public string? PaymentTransactionId { get; private set; }

    public string? PaymentIdempotencyKey { get; private set; }

    public string? CancellationReason { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Order Create(Guid customerId, DateTimeOffset now)
    {
        if (customerId == Guid.Empty)
        {
            throw new DomainException("order.customer_required", "Pedido precisa de um cliente.");
        }

        return new Order(OrderId.New(), customerId, now);
    }

    public bool CanTransitionTo(OrderStatus target) => AllowedTransitions[Status].Contains(target);

    public void EnsureCanTransitionTo(OrderStatus target)
    {
        if (!CanTransitionTo(target))
        {
            throw new InvalidOrderStateException(Status, target);
        }
    }

    /// <summary>Adds a line, or increases the quantity when the SKU is already in the order.</summary>
    public void AddItem(Sku sku, string description, Money unitPrice, Quantity quantity, DateTimeOffset now)
    {
        if (Status != OrderStatus.Draft)
        {
            throw new InvalidOrderStateException(Status, "order.not_editable",
                $"Itens só podem ser adicionados com o pedido em rascunho. Situação atual: {Status.ToDisplayName()}.");
        }

        var text = description?.Trim() ?? string.Empty;
        if (text.Length is 0 or > OrderItem.MaxDescriptionLength)
        {
            throw new DomainException("item.description_invalid",
                $"Descrição do item é obrigatória e tem no máximo {OrderItem.MaxDescriptionLength} caracteres.");
        }

        var existing = _items.Find(item => item.Sku == sku);
        if (existing is not null)
        {
            if (existing.UnitPrice != unitPrice)
            {
                throw new DomainException("item.price_mismatch",
                    $"O SKU {sku} já está no pedido com outro preço unitário ({existing.UnitPrice}).");
            }

            existing.Increase(quantity);
        }
        else
        {
            if (_items.Count >= MaxItems)
            {
                throw new DomainException("order.item_limit", $"Pedido aceita no máximo {MaxItems} itens diferentes.");
            }

            _items.Add(new OrderItem(sku, text, unitPrice, quantity));
        }

        UpdatedAt = now;
    }

    public void Confirm(DateTimeOffset now)
    {
        EnsureCanTransitionTo(OrderStatus.Confirmed);
        if (_items.Count == 0)
        {
            throw new DomainException("order.empty", "Pedido sem itens não pode ser confirmado.");
        }

        MoveTo(OrderStatus.Confirmed, now);
        Raise(new OrderConfirmed(Id, Total, now));
    }

    public void RegisterPayment(string transactionId, string idempotencyKey, Money amount, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transactionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        EnsureCanTransitionTo(OrderStatus.Paid);
        if (amount != Total)
        {
            throw new DomainException("payment.amount_mismatch",
                $"Valor pago ({amount}) é diferente do total do pedido ({Total}).");
        }

        PaymentTransactionId = transactionId;
        PaymentIdempotencyKey = idempotencyKey;
        MoveTo(OrderStatus.Paid, now);
        Raise(new OrderPaid(Id, transactionId, amount, now));
    }

    public void Ship(DateTimeOffset now)
    {
        EnsureCanTransitionTo(OrderStatus.Shipped);
        MoveTo(OrderStatus.Shipped, now);
    }

    /// <summary>Cancels the order. Shipped orders have no transition to Cancelled, so they are rejected.</summary>
    public void Cancel(string reason, DateTimeOffset now)
    {
        EnsureCanTransitionTo(OrderStatus.Cancelled);
        var text = reason?.Trim() ?? string.Empty;
        if (text.Length is 0 or > MaxCancellationReasonLength)
        {
            throw new DomainException("order.cancellation_reason_invalid",
                $"Motivo do cancelamento é obrigatório e tem no máximo {MaxCancellationReasonLength} caracteres.");
        }

        var previous = Status;
        CancellationReason = text;
        MoveTo(OrderStatus.Cancelled, now);
        Raise(new OrderCancelled(Id, text, previous, now));
    }

    public OrderSnapshot ToSnapshot() => new(
        Id.Value,
        CustomerId,
        Status,
        _items.Select(i => new OrderItemSnapshot(i.Sku.Value, i.Description, i.UnitPrice.Cents, i.Quantity.Value)).ToArray(),
        PaymentTransactionId,
        PaymentIdempotencyKey,
        CancellationReason,
        CreatedAt,
        UpdatedAt,
        Version);

    /// <summary>Rebuilds a stored order. Value objects validate their data again on the way in.</summary>
    public static Order FromSnapshot(OrderSnapshot snapshot)
    {
        var order = new Order(new OrderId(snapshot.Id), snapshot.CustomerId, snapshot.CreatedAt)
        {
            Status = snapshot.Status,
            PaymentTransactionId = snapshot.PaymentTransactionId,
            PaymentIdempotencyKey = snapshot.PaymentIdempotencyKey,
            CancellationReason = snapshot.CancellationReason,
            UpdatedAt = snapshot.UpdatedAt,
        };

        foreach (var item in snapshot.Items)
        {
            order._items.Add(new OrderItem(
                Sku.From(item.Sku), item.Description, Money.FromCents(item.UnitPriceCents), Quantity.Of(item.Quantity)));
        }

        order.MarkAsPersisted(snapshot.Version);
        return order;
    }

    private void MoveTo(OrderStatus target, DateTimeOffset now)
    {
        Status = target;
        UpdatedAt = now;
    }
}
