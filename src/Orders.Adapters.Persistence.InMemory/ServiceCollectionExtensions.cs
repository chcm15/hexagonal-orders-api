using Microsoft.Extensions.DependencyInjection;
using Orders.Application.Ports;

namespace Orders.Adapters.Persistence.InMemory;

public static class ServiceCollectionExtensions
{
    /// <summary>Singleton, so data lives while the process runs and is lost on restart.</summary>
    public static IServiceCollection AddInMemoryPersistence(this IServiceCollection services) =>
        services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
}
