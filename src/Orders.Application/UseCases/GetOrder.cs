using Orders.Application.Ports;

namespace Orders.Application.UseCases;

public sealed class GetOrder(IOrderRepository orders)
{
    public async Task<OrderView> ExecuteAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetRequiredAsync(orderId, cancellationToken);
        return OrderView.From(order);
    }
}
