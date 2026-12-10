using Orders.Adapters.Payments.Fake;
using Orders.Adapters.Persistence.InMemory;
using Orders.Application.Ports;
using Orders.Application.UseCases;
using Orders.Domain;

namespace Orders.Application.Tests;

internal sealed class FixedClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 3, 2, 12, 0, 0, TimeSpan.Zero);
}

internal sealed class RecordingEventPublisher : IEventPublisher
{
    public List<IDomainEvent> Published { get; } = [];

    public Task PublishAsync(IReadOnlyList<IDomainEvent> events, CancellationToken cancellationToken)
    {
        Published.AddRange(events);
        return Task.CompletedTask;
    }
}

/// <summary>Wraps a repository and can fail the next save, to simulate a crash after the charge.</summary>
internal sealed class FailingRepository(IOrderRepository inner) : IOrderRepository
{
    public bool FailNextSave { get; set; }

    public Task<Order?> GetAsync(OrderId id, CancellationToken cancellationToken) => inner.GetAsync(id, cancellationToken);

    public Task SaveAsync(Order order, CancellationToken cancellationToken)
    {
        if (FailNextSave)
        {
            FailNextSave = false;
            throw new IOException("Falha simulada ao gravar.");
        }

        return inner.SaveAsync(order, cancellationToken);
    }
}

/// <summary>Real use cases wired to the in-memory adapters, the same way the API wires them.</summary>
internal sealed class UseCases
{
    public UseCases(long declineAboveCents = 500_000)
    {
        Repository = new FailingRepository(Store);
        Gateway = new FakePaymentGateway(new FakePaymentGatewayOptions { DeclineAboveCents = declineAboveCents });
    }

    public InMemoryOrderRepository Store { get; } = new();

    public FailingRepository Repository { get; }

    public FakePaymentGateway Gateway { get; }

    public FixedClock Clock { get; } = new();

    public RecordingEventPublisher Events { get; } = new();

    public CreateOrder Create => new(Repository, Events, Clock);

    public AddItem AddItem => new(Repository, Events, Clock);

    public ConfirmOrder Confirm => new(Repository, Events, Clock);

    public RegisterPayment Pay => new(Repository, Gateway, Events, Clock);

    public ShipOrder Ship => new(Repository, Events, Clock);

    public CancelOrder Cancel => new(Repository, Events, Clock);

    public GetOrder Get => new(Repository);

    public async Task<OrderView> ConfirmedOrderAsync(long unitPriceCents = 4590, int quantity = 2)
    {
        var order = await Create.ExecuteAsync(Guid.NewGuid());
        await AddItem.ExecuteAsync(new AddItemCommand(order.Id, "CANECA-300", "Caneca de cerâmica 300 ml", unitPriceCents, quantity));
        return await Confirm.ExecuteAsync(order.Id);
    }
}
