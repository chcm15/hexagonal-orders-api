namespace Orders.Domain;

/// <summary>Something relevant that already happened in the domain.</summary>
public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}

public sealed record OrderConfirmed(OrderId OrderId, Money Total, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record OrderPaid(OrderId OrderId, string TransactionId, Money Amount, DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary><see cref="PreviousStatus"/> tells consumers whether a refund is needed (it was <see cref="OrderStatus.Paid"/>).</summary>
public sealed record OrderCancelled(OrderId OrderId, string Reason, OrderStatus PreviousStatus, DateTimeOffset OccurredAt) : IDomainEvent;
