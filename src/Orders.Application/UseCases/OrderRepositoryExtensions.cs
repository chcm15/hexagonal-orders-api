using Orders.Application.Ports;
using Orders.Domain;

namespace Orders.Application.UseCases;

internal static class OrderRepositoryExtensions
{
    public static async Task<Order> GetRequiredAsync(this IOrderRepository orders, Guid id, CancellationToken cancellationToken)
    {
        var orderId = new OrderId(id);
        return await orders.GetAsync(orderId, cancellationToken) ?? throw new OrderNotFoundException(orderId);
    }

    /// <summary>Saves first and publishes after, so events never describe a change that was not stored.</summary>
    public static async Task SaveAndPublishAsync(
        this IOrderRepository orders, Order order, IEventPublisher events, CancellationToken cancellationToken)
    {
        await orders.SaveAsync(order, cancellationToken);
        await events.PublishAsync(order.DequeueDomainEvents(), cancellationToken);
    }
}
