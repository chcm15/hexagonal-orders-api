using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Orders.Adapters.Persistence.Postgres;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public DbSet<OrderRecord> Orders => Set<OrderRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrderRecord>(order =>
        {
            order.ToTable("orders");
            order.HasKey(o => o.Id);
            order.Property(o => o.Id).HasColumnName("id");
            order.Property(o => o.CustomerId).HasColumnName("customer_id");
            order.Property(o => o.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            order.Property(o => o.PaymentTransactionId).HasColumnName("payment_transaction_id").HasMaxLength(100);
            order.Property(o => o.PaymentIdempotencyKey).HasColumnName("payment_idempotency_key").HasMaxLength(64);
            order.Property(o => o.CancellationReason).HasColumnName("cancellation_reason").HasMaxLength(200);
            order.Property(o => o.CreatedAt).HasColumnName("created_at");
            order.Property(o => o.UpdatedAt).HasColumnName("updated_at");

            // Optimistic concurrency: EF adds "WHERE version = <value read>" to every UPDATE.
            order.Property(o => o.Version).HasColumnName("version").IsConcurrencyToken();

            order.HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItemRecord>(item =>
        {
            item.ToTable("order_items");
            item.HasKey(i => new { i.OrderId, i.Sku });
            item.Property(i => i.OrderId).HasColumnName("order_id");
            item.Property(i => i.Sku).HasColumnName("sku").HasMaxLength(32);
            item.Property(i => i.Description).HasColumnName("description").HasMaxLength(120);
            item.Property(i => i.UnitPriceCents).HasColumnName("unit_price_cents");
            item.Property(i => i.Quantity).HasColumnName("quantity");
            item.Property(i => i.Position).HasColumnName("position");
        });
    }
}

/// <summary>Used only by "dotnet ef" to create migrations. It never opens a connection.</summary>
public sealed class OrdersDbContextDesignTimeFactory : IDesignTimeDbContextFactory<OrdersDbContext>
{
    public OrdersDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<OrdersDbContext>().UseNpgsql("Host=localhost;Database=orders").Options);
}
