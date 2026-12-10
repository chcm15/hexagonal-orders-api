namespace Orders.Domain.Tests;

/// <summary>Synthetic data and shortcuts to put an order in a given status.</summary>
internal static class TestOrders
{
    public static readonly DateTimeOffset Now = new(2026, 3, 2, 12, 0, 0, TimeSpan.Zero);
    public static readonly Guid CustomerId = Guid.Parse("00000000-0000-4000-8000-000000000001");

    public static Order Draft() => Order.Create(CustomerId, Now);

    public static Order WithMug()
    {
        var order = Draft();
        order.AddItem(Sku.From("CANECA-300"), "Caneca de cerâmica 300 ml", Money.FromCents(4590), Quantity.Of(2), Now);
        return order;
    }

    public static Order InStatus(OrderStatus status)
    {
        var order = WithMug();
        switch (status)
        {
            case OrderStatus.Confirmed:
                order.Confirm(Now);
                break;
            case OrderStatus.Paid:
                order.Confirm(Now);
                Pay(order);
                break;
            case OrderStatus.Shipped:
                order.Confirm(Now);
                Pay(order);
                order.Ship(Now);
                break;
            case OrderStatus.Cancelled:
                order.Cancel("Cliente desistiu da compra", Now);
                break;
        }

        order.DequeueDomainEvents();
        return order;
    }

    public static void Pay(Order order) => order.RegisterPayment("tx-sintetica-1", "chave-1", order.Total, Now);
}
