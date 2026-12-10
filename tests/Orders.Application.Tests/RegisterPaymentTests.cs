using Orders.Application.UseCases;
using Orders.Domain;

namespace Orders.Application.Tests;

public sealed class RegisterPaymentTests
{
    [Fact]
    public async Task Same_key_twice_charges_once_and_returns_the_same_result()
    {
        var app = new UseCases();
        var order = await app.ConfirmedOrderAsync();

        var first = await app.Pay.ExecuteAsync(new RegisterPaymentCommand(order.Id, "pagamento-123"));
        var replay = await app.Pay.ExecuteAsync(new RegisterPaymentCommand(order.Id, "pagamento-123"));

        Assert.Equal(OrderStatus.Paid, replay.Status);
        Assert.Equal(first.PaymentTransactionId, replay.PaymentTransactionId);
        Assert.Equal(first.Version, replay.Version);
        Assert.Equal(1, app.Gateway.ProcessedCharges);
        Assert.Single(app.Events.Published, e => e is OrderPaid);
    }

    [Fact]
    public async Task Another_key_for_a_paid_order_is_rejected_without_charging()
    {
        var app = new UseCases();
        var order = await app.ConfirmedOrderAsync();
        await app.Pay.ExecuteAsync(new RegisterPaymentCommand(order.Id, "pagamento-123"));

        await Assert.ThrowsAsync<InvalidOrderStateException>(() =>
            app.Pay.ExecuteAsync(new RegisterPaymentCommand(order.Id, "pagamento-456")));

        Assert.Equal(1, app.Gateway.ProcessedCharges);
    }

    [Fact]
    public async Task Retry_after_a_crash_between_charge_and_save_does_not_charge_twice()
    {
        var app = new UseCases();
        var order = await app.ConfirmedOrderAsync();

        app.Repository.FailNextSave = true;
        await Assert.ThrowsAsync<IOException>(() =>
            app.Pay.ExecuteAsync(new RegisterPaymentCommand(order.Id, "pagamento-789")));
        Assert.Equal(OrderStatus.Confirmed, (await app.Get.ExecuteAsync(order.Id)).Status);

        var retried = await app.Pay.ExecuteAsync(new RegisterPaymentCommand(order.Id, "pagamento-789"));

        Assert.Equal(OrderStatus.Paid, retried.Status);
        Assert.Equal(1, app.Gateway.ProcessedCharges);
    }

    [Fact]
    public async Task Declined_payment_keeps_the_order_confirmed()
    {
        var app = new UseCases(declineAboveCents: 5000);
        var order = await app.ConfirmedOrderAsync(unitPriceCents: 4590, quantity: 2);
        var eventsBefore = app.Events.Published.Count;

        await Assert.ThrowsAsync<PaymentDeclinedException>(() =>
            app.Pay.ExecuteAsync(new RegisterPaymentCommand(order.Id, "pagamento-999")));

        var stored = await app.Get.ExecuteAsync(order.Id);
        Assert.Equal(OrderStatus.Confirmed, stored.Status);
        Assert.Null(stored.PaymentTransactionId);
        Assert.Equal(eventsBefore, app.Events.Published.Count);
    }

    [Fact]
    public async Task Draft_order_never_reaches_the_gateway()
    {
        var app = new UseCases();
        var created = await app.Create.ExecuteAsync(Guid.NewGuid());

        await Assert.ThrowsAsync<InvalidOrderStateException>(() =>
            app.Pay.ExecuteAsync(new RegisterPaymentCommand(created.Id, "pagamento-000")));

        Assert.Equal(0, app.Gateway.ProcessedCharges);
    }
}
