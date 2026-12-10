using Orders.Domain;

namespace Orders.Application.Ports;

/// <summary>Driven port for storing orders.</summary>
public interface IOrderRepository
{
    /// <summary>Returns null when the order does not exist.</summary>
    Task<Order?> GetAsync(OrderId id, CancellationToken cancellationToken);

    /// <summary>
    /// Inserts or updates the order. Must throw <see cref="ConcurrencyConflictException"/> when the stored
    /// version is not <see cref="AggregateRoot.Version"/>. On success, calls <see cref="AggregateRoot.MarkAsPersisted"/>
    /// with the new version.
    /// </summary>
    Task SaveAsync(Order order, CancellationToken cancellationToken);
}
