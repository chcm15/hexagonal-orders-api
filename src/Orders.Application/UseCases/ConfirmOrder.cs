using Orders.Application.Ports;

namespace Orders.Application.UseCases;

public sealed class ConfirmOrder(IOrderRepository orders, IEventPublisher events, IClock clock)
{
    public async Task<OrderView> ExecuteAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetRequiredAsync(orderId, cancellationToken);
        order.Confirm(clock.UtcNow);
        await orders.SaveAndPublishAsync(order, events, cancellationToken);
        return OrderView.From(order);
    }
}
