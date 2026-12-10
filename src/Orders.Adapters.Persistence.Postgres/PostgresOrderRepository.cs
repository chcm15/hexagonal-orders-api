using Microsoft.EntityFrameworkCore;
using Npgsql;
using Orders.Application;
using Orders.Application.Ports;
using Orders.Domain;

namespace Orders.Adapters.Persistence.Postgres;

public sealed class PostgresOrderRepository(OrdersDbContext db) : IOrderRepository
{
    public async Task<Order?> GetAsync(OrderId id, CancellationToken cancellationToken)
    {
        var record = await db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .SingleOrDefaultAsync(o => o.Id == id.Value, cancellationToken);

        return record is null ? null : Order.FromSnapshot(record.ToSnapshot());
    }

    public async Task SaveAsync(Order order, CancellationToken cancellationToken)
    {
        var snapshot = order.ToSnapshot();
        var nextVersion = snapshot.Version + 1;

        var record = await db.Orders
            .Include(o => o.Items)
            .SingleOrDefaultAsync(o => o.Id == snapshot.Id, cancellationToken);

        if (record is null)
        {
            if (snapshot.Version != 0)
            {
                throw new ConcurrencyConflictException(order.Id, snapshot.Version);
            }

            record = new OrderRecord { Id = snapshot.Id };
            db.Orders.Add(record);
        }
        else if (record.Version != snapshot.Version)
        {
            // Fast path. The concurrency token still protects the gap between this read and the write.
            throw new ConcurrencyConflictException(order.Id, snapshot.Version);
        }

        record.CopyFrom(snapshot, nextVersion);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            throw new ConcurrencyConflictException(order.Id, snapshot.Version);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two inserts of the same new order raced; the second one loses.
            db.ChangeTracker.Clear();
            throw new ConcurrencyConflictException(order.Id, snapshot.Version);
        }

        order.MarkAsPersisted(nextVersion);
    }
}
