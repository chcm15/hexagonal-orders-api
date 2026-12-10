using Orders.Application.Ports;
using Orders.Domain;

namespace Orders.Application.UseCases;

public sealed record AddItemCommand(Guid OrderId, string Sku, string Description, long UnitPriceCents, int Quantity);

public sealed class AddItem(IOrderRepository orders, IEventPublisher events, IClock clock)
{
    public async Task<OrderView> ExecuteAsync(AddItemCommand command, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetRequiredAsync(command.OrderId, cancellationToken);
        order.AddItem(
            Sku.From(command.Sku),
            command.Description,
            Money.FromCents(command.UnitPriceCents),
            Quantity.Of(command.Quantity),
            clock.UtcNow);
        await orders.SaveAndPublishAsync(order, events, cancellationToken);
        return OrderView.From(order);
    }
}
