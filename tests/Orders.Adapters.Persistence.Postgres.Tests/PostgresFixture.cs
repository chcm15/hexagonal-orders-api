using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Orders.Adapters.Persistence.Postgres.Tests;

/// <summary>One disposable PostgreSQL container for the whole test collection, with the migrations applied.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string Image = "postgres:18-alpine";

    private PostgreSqlContainer? _container;

    public string ConnectionString =>
        _container?.GetConnectionString() ?? throw new InvalidOperationException("Container do PostgreSQL não foi iniciado.");

    public async ValueTask InitializeAsync()
    {
        if (!DockerAvailability.ShouldRun)
        {
            return;
        }

        _container = new PostgreSqlBuilder(Image).Build();
        await _container.StartAsync();

        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public OrdersDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<OrdersDbContext>().UseNpgsql(ConnectionString).Options);

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "PostgreSQL";
}
