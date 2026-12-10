namespace Orders.Application.Ports;

/// <summary>Driven port for the current time, so tests control it.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
