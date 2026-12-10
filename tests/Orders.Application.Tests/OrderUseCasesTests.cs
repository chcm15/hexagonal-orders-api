using Orders.Application.UseCases;
using Orders.Domain;

namespace Orders.Application.Tests;

public sealed class OrderUseCasesTests
{
    private readonly UseCases _app = new();

    [Fact]
    public async Task Order_goes_from_draft_to_shipped_and_publishes_events_in_order()
    {
        var created = await _app.Create.ExecuteAsync(Guid.NewGuid());
        await _app.AddItem.ExecuteAsync(new AddItemCommand(created.Id, "CANECA-300", "Caneca de cerâmica 300 ml", 4590, 2));
        await _app.AddItem.ExecuteAsync(new AddItemCommand(created.Id, "CADERNO-A5", "Caderno pautado A5", 2490, 1));
        await _app.Confirm.ExecuteAsync(created.Id);
        await _app.Pay.ExecuteAsync(new RegisterPaymentCommand(created.Id, "pagamento-001"));
        var shipped = await _app.Ship.ExecuteAsync(created.Id);

        Assert.Equal(OrderStatus.Shipped, shipped.Status);
        Assert.Equal(11670, shipped.TotalCents);
        Assert.Equal(6, shipped.Version);
        Assert.Collection(_app.Events.Published,
            e => Assert.IsType<OrderConfirmed>(e),
            e => Assert.IsType<OrderPaid>(e));
    }

    [Fact]
    public async Task Unknown_order_is_reported_as_not_found()
    {
        await Assert.ThrowsAsync<OrderNotFoundException>(() => _app.Get.ExecuteAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Two_writers_on_the_same_version_conflict()
    {
        var created = await _app.Create.ExecuteAsync(Guid.NewGuid());
        var id = new OrderId(created.Id);
        var first = (await _app.Store.GetAsync(id, CancellationToken.None))!;
        var second = (await _app.Store.GetAsync(id, CancellationToken.None))!;

        first.AddItem(Sku.From("CANECA-300"), "Caneca de cerâmica 300 ml", Money.FromCents(4590), Quantity.Of(1), _app.Clock.UtcNow);
        await _app.Store.SaveAsync(first, CancellationToken.None);

        second.AddItem(Sku.From("CADERNO-A5"), "Caderno pautado A5", Money.FromCents(2490), Quantity.Of(1), _app.Clock.UtcNow);
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => _app.Store.SaveAsync(second, CancellationToken.None));

        var stored = await _app.Get.ExecuteAsync(created.Id);
        Assert.Equal("CANECA-300", Assert.Single(stored.Items).Sku);
    }

    [Fact]
    public async Task Cancelling_a_paid_order_publishes_the_previous_status()
    {
        var order = await _app.ConfirmedOrderAsync();
        await _app.Pay.ExecuteAsync(new RegisterPaymentCommand(order.Id, "pagamento-002"));

        var cancelled = await _app.Cancel.ExecuteAsync(new CancelOrderCommand(order.Id, "Produto sem estoque"));

        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        var published = Assert.IsType<OrderCancelled>(_app.Events.Published[^1]);
        Assert.Equal(OrderStatus.Paid, published.PreviousStatus);
    }

    [Fact]
    public async Task Failed_business_rule_does_not_save_or_publish()
    {
        var created = await _app.Create.ExecuteAsync(Guid.NewGuid());

        await Assert.ThrowsAsync<DomainException>(() => _app.Confirm.ExecuteAsync(created.Id));

        var stored = await _app.Get.ExecuteAsync(created.Id);
        Assert.Equal(OrderStatus.Draft, stored.Status);
        Assert.Equal(1, stored.Version);
        Assert.Empty(_app.Events.Published);
    }
}
