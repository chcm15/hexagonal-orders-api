using Orders.Application.Ports;

namespace Orders.Application.UseCases;

public sealed record CancelOrderCommand(Guid OrderId, string Reason);

public sealed class CancelOrder(IOrderRepository orders, IEventPublisher events, IClock clock)
{
    public async Task<OrderView> ExecuteAsync(CancelOrderCommand command, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetRequiredAsync(command.OrderId, cancellationToken);
        order.Cancel(command.Reason, clock.UtcNow);
        await orders.SaveAndPublishAsync(order, events, cancellationToken);
        return OrderView.From(order);
    }
}
