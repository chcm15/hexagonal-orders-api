using static Orders.Domain.OrderStatus;

namespace Orders.Domain.Tests;

public sealed class OrderStatusMachineTests
{
    // Written out by hand on purpose: the test must not reuse the table it is checking.
    private static readonly HashSet<(OrderStatus From, OrderStatus To)> Allowed =
    [
        (Draft, Confirmed),
        (Draft, Cancelled),
        (Confirmed, Paid),
        (Confirmed, Cancelled),
        (Paid, Shipped),
        (Paid, Cancelled),
    ];

    public static TheoryData<OrderStatus, OrderStatus> EveryPair()
    {
        var data = new TheoryData<OrderStatus, OrderStatus>();
        foreach (var from in Enum.GetValues<OrderStatus>())
        {
            // Draft is only an initial status: no operation moves an order back to it.
            foreach (var to in new[] { Confirmed, Paid, Shipped, Cancelled })
            {
                data.Add(from, to);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EveryPair))]
    public void Only_documented_transitions_are_accepted(OrderStatus from, OrderStatus to)
    {
        var order = TestOrders.InStatus(from);

        if (Allowed.Contains((from, to)))
        {
            MoveTo(order, to);
            Assert.Equal(to, order.Status);
        }
        else
        {
            var error = Assert.Throws<InvalidOrderStateException>(() => MoveTo(order, to));
            Assert.Equal("order.invalid_transition", error.Code);
            Assert.Equal(from, order.Status);
        }
    }

    private static void MoveTo(Order order, OrderStatus target)
    {
        switch (target)
        {
            case Confirmed:
                order.Confirm(TestOrders.Now);
                break;
            case Paid:
                TestOrders.Pay(order);
                break;
            case Shipped:
                order.Ship(TestOrders.Now);
                break;
            case Cancelled:
                order.Cancel("Pedido duplicado", TestOrders.Now);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(target));
        }
    }
}
