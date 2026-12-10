using System.Text.Json.Serialization;
using Orders.Adapters.Persistence.Postgres;
using Orders.Api.Composition;
using Orders.Api.Endpoints;
using Orders.Api.Errors;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemDetailsCustomization.Apply);
builder.Services.AddExceptionHandler<ExceptionToProblemDetailsHandler>();
builder.Services.AddValidation();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var persistence = builder.Services.AddOrders(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.MapHealthChecks("/health");
app.MapOrderEndpoints();

if (persistence is { Provider: PersistenceProvider.Postgres, ApplyMigrationsOnStartup: true })
{
    await app.Services.MigrateOrdersDatabaseAsync();
}

await app.RunAsync();

/// <summary>Exposed so the API tests can use WebApplicationFactory&lt;Program&gt;.</summary>
public partial class Program;
