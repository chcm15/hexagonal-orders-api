namespace Orders.Domain;

/// <summary>
/// A business rule was violated. <see cref="Code"/> is a stable identifier that clients can rely on;
/// the message is meant for people.
/// </summary>
public class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>
/// The operation is not allowed in the current status of the order (for example, an invalid transition).
/// </summary>
public sealed class InvalidOrderStateException : DomainException
{
    public InvalidOrderStateException(OrderStatus current, OrderStatus target)
        : base("order.invalid_transition",
            $"Transição inválida: o pedido está {current.ToDisplayName()} e não pode passar para {target.ToDisplayName()}.")
    {
        Current = current;
        Target = target;
    }

    public InvalidOrderStateException(OrderStatus current, string code, string message)
        : base(code, message)
    {
        Current = current;
    }

    public OrderStatus Current { get; }

    public OrderStatus? Target { get; }
}
