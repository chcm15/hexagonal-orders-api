using Microsoft.AspNetCore.Diagnostics;
using Orders.Application;
using Orders.Domain;

namespace Orders.Api.Errors;

/// <summary>
/// Translates domain and application errors into RFC 9457 problem details. The "code" extension carries
/// the stable error code; anything not listed here falls through to the default 500 response.
/// </summary>
public sealed class ExceptionToProblemDetailsHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, code) = exception switch
        {
            // Malformed JSON or a missing body. Development throws it; without this it would become a 500.
            BadHttpRequestException e => (e.StatusCode, "Requisição inválida", "request.invalid"),
            OrderNotFoundException => (StatusCodes.Status404NotFound, "Pedido não encontrado", "order.not_found"),
            ConcurrencyConflictException => (StatusCodes.Status409Conflict, "Conflito de concorrência", "order.concurrency_conflict"),
            InvalidOrderStateException e => (StatusCodes.Status409Conflict, "Operação não permitida na situação atual do pedido", e.Code),
            PaymentDeclinedException => (StatusCodes.Status402PaymentRequired, "Pagamento recusado", "payment.declined"),
            DomainException e => (StatusCodes.Status422UnprocessableEntity, "Regra de negócio violada", e.Code),
            _ => (0, string.Empty, string.Empty),
        };

        if (status == 0)
        {
            return false;
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = status,
                Title = title,
                Detail = exception.Message,
                Extensions = { ["code"] = code },
            },
        });
    }
}
