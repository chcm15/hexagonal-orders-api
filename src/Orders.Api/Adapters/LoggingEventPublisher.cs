using Orders.Application.Ports;
using Orders.Domain;

namespace Orders.Api.Adapters;

/// <summary>
/// Writes domain events to the log. A broker adapter (with an outbox) would implement the same port.
/// </summary>
public sealed class LoggingEventPublisher(ILogger<LoggingEventPublisher> logger) : IEventPublisher
{
    public Task PublishAsync(IReadOnlyList<IDomainEvent> events, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in events)
        {
            logger.LogInformation("Domain event {EventType}: {@Event}", domainEvent.GetType().Name, domainEvent);
        }

        return Task.CompletedTask;
    }
}
