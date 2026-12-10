using Orders.Domain;

namespace Orders.Application;

public sealed class OrderNotFoundException(OrderId orderId)
    : Exception($"Pedido {orderId} não encontrado.")
{
    public OrderId OrderId { get; } = orderId;
}

/// <summary>Another operation saved the same order first. The client should reload and try again.</summary>
public sealed class ConcurrencyConflictException(OrderId orderId, int expectedVersion)
    : Exception($"O pedido {orderId} foi alterado por outra operação (versão esperada: {expectedVersion}). Consulte de novo e repita.")
{
    public OrderId OrderId { get; } = orderId;

    public int ExpectedVersion { get; } = expectedVersion;
}

public sealed class PaymentDeclinedException(string reason)
    : Exception($"Pagamento recusado: {reason}")
{
    public string Reason { get; } = reason;
}
