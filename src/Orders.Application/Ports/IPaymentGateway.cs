using Orders.Domain;

namespace Orders.Application.Ports;

/// <summary>
/// Driven port for charging an order. Implementations must be idempotent by <see cref="PaymentRequest.IdempotencyKey"/>:
/// the same key returns the same result and never charges twice.
/// </summary>
public interface IPaymentGateway
{
    Task<PaymentResult> ChargeAsync(PaymentRequest request, CancellationToken cancellationToken);
}

public sealed record PaymentRequest(OrderId OrderId, Money Amount, string IdempotencyKey);

public sealed record PaymentResult(bool Approved, string? TransactionId, Money Amount, string? DeclineReason)
{
    public static PaymentResult Approve(string transactionId, Money amount) => new(true, transactionId, amount, null);

    public static PaymentResult Decline(string reason) => new(false, null, Money.Zero, reason);
}
