using Orders.Application;
using Orders.Application.Ports;
using Orders.Domain;

namespace Orders.Adapters.Persistence.InMemory;

/// <summary>
/// Keeps snapshots, not live objects: each read builds a new aggregate, like a database would.
/// That keeps the optimistic concurrency check honest when two requests load the same order.
/// </summary>
public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly Dictionary<OrderId, OrderSnapshot> _store = [];
    private readonly Lock _gate = new();

    public Task<Order?> GetAsync(OrderId id, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return Task.FromResult(_store.TryGetValue(id, out var snapshot) ? Order.FromSnapshot(snapshot) : null);
        }
    }

    public Task SaveAsync(Order order, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var storedVersion = _store.TryGetValue(order.Id, out var stored) ? stored.Version : 0;
            if (storedVersion != order.Version)
            {
                throw new ConcurrencyConflictException(order.Id, order.Version);
            }

            var nextVersion = order.Version + 1;
            _store[order.Id] = order.ToSnapshot() with { Version = nextVersion };
            order.MarkAsPersisted(nextVersion);
        }

        return Task.CompletedTask;
    }
}
