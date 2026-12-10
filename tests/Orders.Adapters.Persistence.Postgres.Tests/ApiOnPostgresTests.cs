using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Orders.Adapters.Persistence.Postgres.Tests;

/// <summary>Same API, other adapter: only configuration changes, which is the point of the hexagon.</summary>
[Collection(PostgresCollection.Name)]
public sealed class ApiOnPostgresTests(PostgresFixture postgres)
{
    [DockerFact]
    public async Task Api_switches_to_postgres_by_configuration()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Persistence:Provider", "Postgres");
            builder.UseSetting("Persistence:ApplyMigrationsOnStartup", "true");
            builder.UseSetting("ConnectionStrings:Orders", postgres.ConnectionString);
        });
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var health = await client.GetAsync("/health", ct);
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);

        var created = await client.PostAsJsonAsync("/orders", new { customerId = Guid.NewGuid() }, ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var location = created.Headers.Location!;

        var item = await client.PostAsJsonAsync($"{location}/items",
            new { sku = "CANECA-300", description = "Caneca de cerâmica 300 ml", unitPriceCents = 4590, quantity = 1 }, ct);
        Assert.Equal(HttpStatusCode.OK, item.StatusCode);

        await using var db = postgres.CreateDbContext();
        var id = Guid.Parse(location.OriginalString.Split('/')[^1]);
        var row = await db.Orders.FindAsync([id], ct);
        Assert.NotNull(row);
        Assert.Equal(2, row.Version);
    }
}
