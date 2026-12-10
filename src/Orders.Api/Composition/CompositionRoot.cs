using Orders.Adapters.Payments.Fake;
using Orders.Adapters.Persistence.InMemory;
using Orders.Adapters.Persistence.Postgres;
using Orders.Api.Adapters;
using Orders.Application.Ports;
using Orders.Application.UseCases;

namespace Orders.Api.Composition;

public enum PersistenceProvider
{
    InMemory,
    Postgres,
}

public sealed class PersistenceOptions
{
    public const string Section = "Persistence";

    public PersistenceProvider Provider { get; set; } = PersistenceProvider.InMemory;

    public bool ApplyMigrationsOnStartup { get; set; }
}

/// <summary>
/// The only place that knows every adapter. Configuration decides which ones are plugged into the ports.
/// </summary>
public static class CompositionRoot
{
    public static PersistenceOptions AddOrders(this IServiceCollection services, IConfiguration configuration)
    {
        var persistence = configuration.GetSection(PersistenceOptions.Section).Get<PersistenceOptions>() ?? new();
        var healthChecks = services.AddHealthChecks();

        switch (persistence.Provider)
        {
            case PersistenceProvider.Postgres:
                var connectionString = configuration.GetConnectionString("Orders");
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    throw new InvalidOperationException(
                        "Persistence:Provider=Postgres exige a connection string 'Orders' (variável ConnectionStrings__Orders).");
                }

                services.AddPostgresPersistence(connectionString);
                healthChecks.AddDbContextCheck<OrdersDbContext>("postgres");
                break;

            default:
                services.AddInMemoryPersistence();
                break;
        }

        services.AddFakePayments(configuration.GetSection("Payments:Fake").Get<FakePaymentGatewayOptions>() ?? new());
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IEventPublisher, LoggingEventPublisher>();

        services.AddScoped<CreateOrder>();
        services.AddScoped<AddItem>();
        services.AddScoped<ConfirmOrder>();
        services.AddScoped<RegisterPayment>();
        services.AddScoped<ShipOrder>();
        services.AddScoped<CancelOrder>();
        services.AddScoped<GetOrder>();

        return persistence;
    }
}
