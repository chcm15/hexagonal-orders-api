namespace Orders.Domain;

/// <summary>
/// Base for aggregate roots: collects domain events and carries the version used for optimistic concurrency.
/// </summary>
public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = [];

    /// <summary>Version of the stored state this instance reflects. Zero means it was never saved.</summary>
    public int Version { get; private set; }

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    /// <summary>Returns the pending events and clears them, so each event is published only once.</summary>
    public IReadOnlyList<IDomainEvent> DequeueDomainEvents()
    {
        var events = _domainEvents.ToArray();
        _domainEvents.Clear();
        return events;
    }

    /// <summary>Called by repositories after loading the aggregate or after a successful write.</summary>
    public void MarkAsPersisted(int version)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(version, Version);
        Version = version;
    }

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
}
