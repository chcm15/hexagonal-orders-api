namespace Orders.Domain;

public enum OrderStatus
{
    Draft,
    Confirmed,
    Paid,
    Shipped,
    Cancelled,
}

public static class OrderStatusExtensions
{
    /// <summary>Portuguese name used in messages shown to people.</summary>
    public static string ToDisplayName(this OrderStatus status) => status switch
    {
        OrderStatus.Draft => "Rascunho",
        OrderStatus.Confirmed => "Confirmado",
        OrderStatus.Paid => "Pago",
        OrderStatus.Shipped => "Enviado",
        OrderStatus.Cancelled => "Cancelado",
        _ => status.ToString(),
    };
}
