using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Orders.Application.UseCases;

namespace Orders.Api.Endpoints;

/// <summary>REST routes. Each handler only translates HTTP into a use case call and back.</summary>
public static class OrderEndpoints
{
    public const string IdempotencyKeyHeader = "Idempotency-Key";

    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/orders").WithTags("Pedidos");

        orders.MapPost("/", async (CreateOrderRequest request, CreateOrder useCase, CancellationToken ct) =>
            {
                var order = await useCase.ExecuteAsync(request.CustomerId!.Value, ct);
                return TypedResults.Created($"/orders/{order.Id}", order);
            })
            .WithSummary("Cria um pedido em rascunho")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        orders.MapGet("/{id:guid}", async (Guid id, GetOrder useCase, CancellationToken ct) =>
                TypedResults.Ok(await useCase.ExecuteAsync(id, ct)))
            .WithSummary("Consulta um pedido")
            .ProducesProblem(StatusCodes.Status404NotFound);

        orders.MapPost("/{id:guid}/items", async (Guid id, AddItemRequest request, AddItem useCase, CancellationToken ct) =>
                TypedResults.Ok(await useCase.ExecuteAsync(
                    new AddItemCommand(id, request.Sku!, request.Description!, request.UnitPriceCents!.Value, request.Quantity), ct)))
            .WithSummary("Adiciona um item (ou soma a quantidade, se o SKU já estiver no pedido)")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        orders.MapPost("/{id:guid}/confirm", async (Guid id, ConfirmOrder useCase, CancellationToken ct) =>
                TypedResults.Ok(await useCase.ExecuteAsync(id, ct)))
            .WithSummary("Confirma o pedido (precisa de pelo menos um item)")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        orders.MapPost("/{id:guid}/payment", async Task<Results<Ok<OrderView>, ValidationProblem>> (
                Guid id,
                [FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey,
                RegisterPayment useCase,
                CancellationToken ct) =>
            {
                var key = idempotencyKey?.Trim();
                if (string.IsNullOrEmpty(key) || key.Length > RegisterPayment.MaxIdempotencyKeyLength)
                {
                    return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                    {
                        [IdempotencyKeyHeader] = [$"Envie o cabeçalho {IdempotencyKeyHeader} com 1 a {RegisterPayment.MaxIdempotencyKeyLength} caracteres."],
                    });
                }

                return TypedResults.Ok(await useCase.ExecuteAsync(new RegisterPaymentCommand(id, key), ct));
            })
            .WithSummary("Registra o pagamento pelo gateway. Repetir com a mesma chave não cobra de novo.")
            .ProducesProblem(StatusCodes.Status402PaymentRequired)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        orders.MapPost("/{id:guid}/ship", async (Guid id, ShipOrder useCase, CancellationToken ct) =>
                TypedResults.Ok(await useCase.ExecuteAsync(id, ct)))
            .WithSummary("Marca o pedido pago como enviado")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        orders.MapPost("/{id:guid}/cancel", async (Guid id, CancelOrderRequest request, CancelOrder useCase, CancellationToken ct) =>
                TypedResults.Ok(await useCase.ExecuteAsync(new CancelOrderCommand(id, request.Reason!), ct)))
            .WithSummary("Cancela o pedido (só antes do envio)")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
