using Microsoft.Extensions.DependencyInjection;
using Orders.Application.Ports;

namespace Orders.Adapters.Payments.Fake;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFakePayments(this IServiceCollection services, FakePaymentGatewayOptions options)
    {
        services.AddSingleton(options);
        services.AddSingleton<FakePaymentGateway>();
        services.AddSingleton<IPaymentGateway>(sp => sp.GetRequiredService<FakePaymentGateway>());
        return services;
    }
}
