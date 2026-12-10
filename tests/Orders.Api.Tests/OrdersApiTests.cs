using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Orders.Api.Tests;

/// <summary>Runs the real API in memory, with the default (in-memory) adapters chosen by configuration.</summary>
public sealed class OrdersApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Health_check_reports_healthy()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task OpenApi_document_describes_the_routes()
    {
        var document = await _client.GetStringAsync("/openapi/v1.json");

        Assert.Contains("\"/orders/{id}/payment\"", document);
        Assert.Contains("Idempotency-Key", document);
    }

    [Fact]
    public async Task Order_lifecycle_over_http()
    {
        var created = await _client.PostAsJsonAsync("/orders", new { customerId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var order = (await created.Content.ReadFromJsonAsync<OrderBody>())!;
        Assert.Equal($"/orders/{order.Id}", created.Headers.Location?.OriginalString);
        Assert.Equal("Draft", order.Status);

        await _client.AddItemAsync(order.Id, "CANECA-300", 4590, 2);
        await _client.AddItemAsync(order.Id, "CADERNO-A5", 2490, 1);
        var confirmed = await _client.PostAsync($"/orders/{order.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);

        var paid = await _client.PayAsync(order.Id, "pagamento-http-1");
        Assert.Equal(HttpStatusCode.OK, paid.StatusCode);
        var shipped = await _client.PostAsync($"/orders/{order.Id}/ship", null);
        Assert.Equal(HttpStatusCode.OK, shipped.StatusCode);

        var current = await _client.GetFromJsonAsync<OrderBody>($"/orders/{order.Id}");
        Assert.Equal("Shipped", current!.Status);
        Assert.Equal(11670, current.TotalCents);
        Assert.Equal(2, current.Items.Count);
        Assert.NotNull(current.PaymentTransactionId);
    }

    [Fact]
    public async Task Invalid_item_returns_400_with_field_errors()
    {
        var order = await _client.CreateOrderAsync();

        var response = await _client.PostAsJsonAsync($"/orders/{order.Id}/items",
            new { sku = "x", description = "Caneca", unitPriceCents = 4590, quantity = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.Equal("A requisição tem dados inválidos", problem.Title);
        Assert.Equal(2, problem.Errors!.Count);
    }

    [Fact]
    public async Task Malformed_json_returns_400_problem()
    {
        using var body = new StringContent("{\"customerId\":", Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/orders", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("request.invalid", (await response.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task Confirming_an_empty_order_returns_422_with_code()
    {
        var order = await _client.CreateOrderAsync();

        var response = await _client.PostAsync($"/orders/{order.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.ReadProblemAsync();
        Assert.Equal("order.empty", problem.Code);
        Assert.Equal($"POST /orders/{order.Id}/confirm", problem.Instance);
    }

    [Fact]
    public async Task Unknown_order_returns_404_problem()
    {
        var response = await _client.GetAsync($"/orders/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("order.not_found", (await response.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task Cancelling_a_shipped_order_returns_409()
    {
        var order = await _client.CreateOrderAsync();
        await _client.AddItemAsync(order.Id, "CANECA-300", 4590, 1);
        await _client.PostAsync($"/orders/{order.Id}/confirm", null);
        await _client.PayAsync(order.Id, "pagamento-http-2");
        await _client.PostAsync($"/orders/{order.Id}/ship", null);

        var response = await _client.PostAsJsonAsync($"/orders/{order.Id}/cancel",
            new { reason = "Arrependimento" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("order.invalid_transition", (await response.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task Payment_without_idempotency_key_returns_400()
    {
        var order = await _client.CreateOrderAsync();

        var response = await _client.PayAsync(order.Id, idempotencyKey: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Idempotency-Key", (await response.ReadProblemAsync()).Errors!.Keys);
    }

    [Fact]
    public async Task Repeating_a_payment_with_the_same_key_returns_the_same_transaction()
    {
        var order = await _client.CreateOrderAsync();
        await _client.AddItemAsync(order.Id, "CANECA-300", 4590, 1);
        await _client.PostAsync($"/orders/{order.Id}/confirm", null);

        var first = await (await _client.PayAsync(order.Id, "pagamento-http-3")).Content.ReadFromJsonAsync<OrderBody>();
        var replay = await _client.PayAsync(order.Id, "pagamento-http-3");

        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        var second = await replay.Content.ReadFromJsonAsync<OrderBody>();
        Assert.Equal(first!.PaymentTransactionId, second!.PaymentTransactionId);
        Assert.Equal(first.Version, second.Version);
    }

    [Fact]
    public async Task Declined_payment_returns_402()
    {
        var order = await _client.CreateOrderAsync();
        await _client.AddItemAsync(order.Id, "NOTEBOOK-15", 350000, 2);
        await _client.PostAsync($"/orders/{order.Id}/confirm", null);

        var response = await _client.PayAsync(order.Id, "pagamento-http-4");

        Assert.Equal(HttpStatusCode.PaymentRequired, response.StatusCode);
        Assert.Equal("payment.declined", (await response.ReadProblemAsync()).Code);
    }
}
