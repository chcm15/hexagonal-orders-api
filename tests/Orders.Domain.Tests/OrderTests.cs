namespace Orders.Domain.Tests;

public sealed class OrderTests
{
    private static readonly DateTimeOffset Now = TestOrders.Now;

    [Fact]
    public void New_order_is_an_empty_draft()
    {
        var order = TestOrders.Draft();

        Assert.Equal(OrderStatus.Draft, order.Status);
        Assert.Empty(order.Items);
        Assert.Equal(Money.Zero, order.Total);
        Assert.Equal(0, order.Version);
    }

    [Fact]
    public void Order_needs_a_customer()
    {
        var error = Assert.Throws<DomainException>(() => Order.Create(Guid.Empty, Now));
        Assert.Equal("order.customer_required", error.Code);
    }

    [Fact]
    public void Adding_the_same_sku_again_sums_the_quantity()
    {
        var order = TestOrders.WithMug();

        order.AddItem(Sku.From("caneca-300"), "Caneca de cerâmica 300 ml", Money.FromCents(4590), Quantity.Of(1), Now);

        var item = Assert.Single(order.Items);
        Assert.Equal(3, item.Quantity.Value);
        Assert.Equal(Money.FromCents(13770), order.Total);
    }

    [Fact]
    public void Same_sku_with_another_price_is_rejected()
    {
        var order = TestOrders.WithMug();

        var error = Assert.Throws<DomainException>(() =>
            order.AddItem(Sku.From("CANECA-300"), "Caneca de cerâmica 300 ml", Money.FromCents(3990), Quantity.Of(1), Now));

        Assert.Equal("item.price_mismatch", error.Code);
    }

    [Fact]
    public void Order_accepts_at_most_the_item_limit()
    {
        var order = TestOrders.Draft();
        for (var i = 1; i <= Order.MaxItems; i++)
        {
            order.AddItem(Sku.From($"ITEM-{i:00}"), $"Item sintético {i}", Money.FromCents(1000), Quantity.Of(1), Now);
        }

        var error = Assert.Throws<DomainException>(() =>
            order.AddItem(Sku.From("ITEM-EXTRA"), "Item além do limite", Money.FromCents(1000), Quantity.Of(1), Now));

        Assert.Equal("order.item_limit", error.Code);
        Assert.Equal(Order.MaxItems, order.Items.Count);
    }

    [Fact]
    public void Items_cannot_change_after_confirmation()
    {
        var order = TestOrders.InStatus(OrderStatus.Confirmed);

        var error = Assert.Throws<InvalidOrderStateException>(() =>
            order.AddItem(Sku.From("CADERNO-A5"), "Caderno pautado A5", Money.FromCents(2490), Quantity.Of(1), Now));

        Assert.Equal("order.not_editable", error.Code);
    }

    [Fact]
    public void Order_without_items_cannot_be_confirmed()
    {
        var order = TestOrders.Draft();

        var error = Assert.Throws<DomainException>(() => order.Confirm(Now));

        Assert.Equal("order.empty", error.Code);
        Assert.Equal(OrderStatus.Draft, order.Status);
    }

    [Fact]
    public void Confirmation_raises_an_event_with_the_total()
    {
        var order = TestOrders.WithMug();

        order.Confirm(Now);

        var confirmed = Assert.IsType<OrderConfirmed>(Assert.Single(order.DomainEvents));
        Assert.Equal(Money.FromCents(9180), confirmed.Total);
    }

    [Fact]
    public void Payment_must_match_the_total()
    {
        var order = TestOrders.InStatus(OrderStatus.Confirmed);

        var error = Assert.Throws<DomainException>(() =>
            order.RegisterPayment("tx-1", "chave-1", Money.FromCents(100), Now));

        Assert.Equal("payment.amount_mismatch", error.Code);
        Assert.Equal(OrderStatus.Confirmed, order.Status);
    }

    [Fact]
    public void Payment_records_transaction_and_raises_event()
    {
        var order = TestOrders.InStatus(OrderStatus.Confirmed);

        order.RegisterPayment("tx-1", "chave-1", order.Total, Now);

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal("tx-1", order.PaymentTransactionId);
        Assert.Equal("chave-1", order.PaymentIdempotencyKey);
        Assert.IsType<OrderPaid>(Assert.Single(order.DomainEvents));
    }

    [Fact]
    public void Shipped_order_cannot_be_cancelled()
    {
        var order = TestOrders.InStatus(OrderStatus.Shipped);

        Assert.Throws<InvalidOrderStateException>(() => order.Cancel("Arrependimento", Now));
        Assert.Equal(OrderStatus.Shipped, order.Status);
    }

    [Fact]
    public void Cancelling_a_paid_order_tells_consumers_it_was_paid()
    {
        var order = TestOrders.InStatus(OrderStatus.Paid);

        order.Cancel("Produto sem estoque", Now);

        var cancelled = Assert.IsType<OrderCancelled>(Assert.Single(order.DomainEvents));
        Assert.Equal(OrderStatus.Paid, cancelled.PreviousStatus);
        Assert.Equal("Produto sem estoque", order.CancellationReason);
    }

    [Fact]
    public void Cancellation_needs_a_reason()
    {
        var order = TestOrders.WithMug();

        var error = Assert.Throws<DomainException>(() => order.Cancel("  ", Now));

        Assert.Equal("order.cancellation_reason_invalid", error.Code);
    }

    [Fact]
    public void Snapshot_round_trip_keeps_state_and_version()
    {
        var order = TestOrders.InStatus(OrderStatus.Paid);
        var stored = order.ToSnapshot() with { Version = 4 };

        var rebuilt = Order.FromSnapshot(stored);

        Assert.Equal(order.Id, rebuilt.Id);
        Assert.Equal(OrderStatus.Paid, rebuilt.Status);
        Assert.Equal(order.Total, rebuilt.Total);
        Assert.Equal("chave-1", rebuilt.PaymentIdempotencyKey);
        Assert.Equal(4, rebuilt.Version);
        Assert.Empty(rebuilt.DomainEvents);
    }
}
