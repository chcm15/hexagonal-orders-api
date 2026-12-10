using Orders.Application;
using Orders.Domain;

namespace Orders.Adapters.Persistence.Postgres.Tests;

[Collection(PostgresCollection.Name)]
public sealed class PostgresOrderRepositoryTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset Now = new(2026, 3, 2, 12, 0, 0, TimeSpan.Zero);

    [DockerFact]
    public async Task Saves_and_loads_the_whole_aggregate()
    {
        var order = Order.Create(Guid.NewGuid(), Now);
        order.AddItem(Sku.From("CANECA-300"), "Caneca de cerâmica 300 ml", Money.FromCents(4590), Quantity.Of(2), Now);
        order.AddItem(Sku.From("CADERNO-A5"), "Caderno pautado A5", Money.FromCents(2490), Quantity.Of(1), Now);
        order.Confirm(Now);
        await SaveInNewContextAsync(order);

        var loaded = await LoadInNewContextAsync(order.Id);

        Assert.NotNull(loaded);
        Assert.Equal(OrderStatus.Confirmed, loaded.Status);
        Assert.Equal(Money.FromCents(11670), loaded.Total);
        Assert.Equal(["CANECA-300", "CADERNO-A5"], loaded.Items.Select(i => i.Sku.Value));
        Assert.Equal(1, loaded.Version);
        Assert.Equal(Now, loaded.UpdatedAt);
    }

    [DockerFact]
    public async Task Each_save_bumps_the_version_and_keeps_item_changes()
    {
        var order = Order.Create(Guid.NewGuid(), Now);
        await SaveInNewContextAsync(order);

        var loaded = (await LoadInNewContextAsync(order.Id))!;
        loaded.AddItem(Sku.From("CANECA-300"), "Caneca de cerâmica 300 ml", Money.FromCents(4590), Quantity.Of(1), Now);
        loaded.AddItem(Sku.From("CANECA-300"), "Caneca de cerâmica 300 ml", Money.FromCents(4590), Quantity.Of(2), Now);
        await SaveInNewContextAsync(loaded);

        var reloaded = (await LoadInNewContextAsync(order.Id))!;
        Assert.Equal(2, reloaded.Version);
        Assert.Equal(3, Assert.Single(reloaded.Items).Quantity.Value);
    }

    [DockerFact]
    public async Task Stale_version_is_rejected_by_the_database()
    {
        var order = Order.Create(Guid.NewGuid(), Now);
        await SaveInNewContextAsync(order);

        var first = (await LoadInNewContextAsync(order.Id))!;
        var second = (await LoadInNewContextAsync(order.Id))!;

        first.Cancel("Pedido duplicado", Now);
        await SaveInNewContextAsync(first);

        second.AddItem(Sku.From("CANECA-300"), "Caneca de cerâmica 300 ml", Money.FromCents(4590), Quantity.Of(1), Now);
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => SaveInNewContextAsync(second));

        var stored = (await LoadInNewContextAsync(order.Id))!;
        Assert.Equal(OrderStatus.Cancelled, stored.Status);
        Assert.Empty(stored.Items);
    }

    private async Task SaveInNewContextAsync(Order order)
    {
        await using var db = postgres.CreateDbContext();
        await new PostgresOrderRepository(db).SaveAsync(order, TestContext.Current.CancellationToken);
    }

    private async Task<Order?> LoadInNewContextAsync(OrderId id)
    {
        await using var db = postgres.CreateDbContext();
        return await new PostgresOrderRepository(db).GetAsync(id, TestContext.Current.CancellationToken);
    }
}
