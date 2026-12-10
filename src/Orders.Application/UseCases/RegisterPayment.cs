using Orders.Application.Ports;
using Orders.Domain;

namespace Orders.Application.UseCases;

public sealed record RegisterPaymentCommand(Guid OrderId, string IdempotencyKey);

/// <summary>
/// Charges the order through the payment gateway port. Idempotent by key at two levels:
/// the order remembers the key that paid it, and the gateway receives the same key, so a retry after a
/// failure between "charged" and "saved" does not charge twice.
/// </summary>
public sealed class RegisterPayment(IOrderRepository orders, IPaymentGateway gateway, IEventPublisher events, IClock clock)
{
    public const int MaxIdempotencyKeyLength = 64;

    public async Task<OrderView> ExecuteAsync(RegisterPaymentCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command.IdempotencyKey);
        var key = command.IdempotencyKey.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(key.Length, MaxIdempotencyKeyLength);

        var order = await orders.GetRequiredAsync(command.OrderId, cancellationToken);

        // Replay of a request that already succeeded: answer with the current state, no new charge.
        if (order.PaymentIdempotencyKey == key)
        {
            return OrderView.From(order);
        }

        // Check before charging, so a cancelled or unconfirmed order never reaches the gateway.
        order.EnsureCanTransitionTo(OrderStatus.Paid);

        var result = await gateway.ChargeAsync(new PaymentRequest(order.Id, order.Total, key), cancellationToken);
        if (!result.Approved)
        {
            throw new PaymentDeclinedException(result.DeclineReason ?? "motivo não informado");
        }

        order.RegisterPayment(result.TransactionId!, key, result.Amount, clock.UtcNow);
        await orders.SaveAndPublishAsync(order, events, cancellationToken);
        return OrderView.From(order);
    }
}
