using Orders.Application.Ports;
using Orders.Domain;

namespace Orders.Adapters.Payments.Fake;

public sealed class FakePaymentGatewayOptions
{
    /// <summary>Amounts above this value are declined, so the unhappy path can be exercised locally.</summary>
    public long DeclineAboveCents { get; set; } = 500_000;
}

/// <summary>
/// Simulated gateway with no network. Behaves like a real one in the part that matters here:
/// the same idempotency key always returns the first result and is charged only once.
/// </summary>
public sealed class FakePaymentGateway(FakePaymentGatewayOptions options) : IPaymentGateway
{
    private readonly Dictionary<string, (OrderId OrderId, PaymentResult Result)> _byKey = [];
    private readonly Lock _gate = new();

    /// <summary>Number of charges actually processed (replays are not counted).</summary>
    public int ProcessedCharges { get; private set; }

    public Task<PaymentResult> ChargeAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (_byKey.TryGetValue(request.IdempotencyKey, out var previous))
            {
                return Task.FromResult(previous.OrderId == request.OrderId
                    ? previous.Result
                    : PaymentResult.Decline("chave de idempotência já usada em outro pedido"));
            }

            var result = request.Amount.Cents > options.DeclineAboveCents
                ? PaymentResult.Decline($"valor acima do limite do gateway simulado ({Money.FromCents(options.DeclineAboveCents)})")
                : PaymentResult.Approve($"fake-{Guid.NewGuid():N}", request.Amount);

            _byKey[request.IdempotencyKey] = (request.OrderId, result);
            ProcessedCharges++;
            return Task.FromResult(result);
        }
    }
}
