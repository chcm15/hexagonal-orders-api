namespace Orders.Api.Errors;

/// <summary>Fills fields that every problem response should carry, in the language of the API.</summary>
public static class ProblemDetailsCustomization
{
    public static void Apply(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        problem.Instance ??= $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";

        if (problem is HttpValidationProblemDetails)
        {
            problem.Title = "A requisição tem dados inválidos";
        }
        else if (problem.Status == StatusCodes.Status500InternalServerError)
        {
            problem.Title = "Erro inesperado";
        }
    }
}
