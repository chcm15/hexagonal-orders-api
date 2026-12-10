using Orders.Domain;

namespace Orders.Application.Ports;

/// <summary>Driven port that delivers domain events after the aggregate was saved.</summary>
public interface IEventPublisher
{
    Task PublishAsync(IReadOnlyList<IDomainEvent> events, CancellationToken cancellationToken);
}
