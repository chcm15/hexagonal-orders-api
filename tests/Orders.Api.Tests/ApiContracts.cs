using System.Net.Http.Json;

namespace Orders.Api.Tests;

// Client-side view of the JSON contract. Kept separate from the server types on purpose:
// if the API changes its shape, these tests break.

public sealed record OrderBody(
    Guid Id,
    string Status,
    List<ItemBody> Items,
    long TotalCents,
    string? PaymentTransactionId,
    string? CancellationReason,
    int Version);

public sealed record ItemBody(string Sku, string Description, long UnitPriceCents, int Quantity, long TotalCents);

public sealed record ProblemBody(
    int Status,
    string Title,
    string? Detail,
    string? Code,
    string? Instance,
    Dictionary<string, string[]>? Errors);

internal static class HttpExtensions
{
    public static async Task<OrderBody> CreateOrderAsync(this HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/orders", new { customerId = Guid.NewGuid() });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OrderBody>())!;
    }

    public static async Task<OrderBody> AddItemAsync(this HttpClient client, Guid orderId, string sku, int unitPriceCents, int quantity)
    {
        var response = await client.PostAsJsonAsync($"/orders/{orderId}/items",
            new { sku, description = $"Produto sintético {sku}", unitPriceCents, quantity });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OrderBody>())!;
    }

    public static Task<HttpResponseMessage> PayAsync(this HttpClient client, Guid orderId, string? idempotencyKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/orders/{orderId}/payment");
        if (idempotencyKey is not null)
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        return client.SendAsync(request);
    }

    public static async Task<ProblemBody> ReadProblemAsync(this HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return (await response.Content.ReadFromJsonAsync<ProblemBody>())!;
    }
}
