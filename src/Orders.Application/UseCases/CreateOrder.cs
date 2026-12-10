using Orders.Application.Ports;
using Orders.Domain;

namespace Orders.Application.UseCases;

public sealed class CreateOrder(IOrderRepository orders, IEventPublisher events, IClock clock)
{
    public async Task<OrderView> ExecuteAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var order = Order.Create(customerId, clock.UtcNow);
        await orders.SaveAndPublishAsync(order, events, cancellationToken);
        return OrderView.From(order);
    }
}
