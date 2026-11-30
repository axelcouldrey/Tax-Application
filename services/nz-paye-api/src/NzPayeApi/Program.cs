using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using NzPayeApi.Api;
using NzPayeApi.Domain;

var builder = WebApplication.CreateBuilder(args);

// Tax rules live in their own file. If they are invalid, the service fails at
// startup ("fail fast"): in Kubernetes the new pods never become ready, so the
// rollout stops and the old version keeps serving.
builder.Configuration.AddJsonFile("tax-rules.json", optional: false, reloadOnChange: false);
builder.Services.AddOptions<TaxRules>()
    .Bind(builder.Configuration.GetSection(TaxRules.SectionName))
    .Validate(rules => rules.Validate().Count == 0, "Tax rules in tax-rules.json are invalid.")
    .ValidateOnStart();
builder.Services.AddSingleton<TakeHomeCalculator>();

// Every error response uses the Problem Details format (RFC 9457).
builder.Services.AddProblemDetails();

// Health checks tell Kubernetes whether to restart a pod (liveness)
// or stop sending it traffic (readiness).
builder.Services.AddHealthChecks();

var app = builder.Build();

// Unhandled exceptions become a Problem Details response, never a stack trace.
// A request the API can't read (bad JSON, missing or unknown fields) is the
// caller's mistake, so it keeps its 400 status; anything else is our fault: 500.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();

app.MapCalculationEndpoints();

// Liveness: runs no checks. If the process can answer, it is alive.
// Never check dependencies here, or a dependency outage restarts every pod.
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
});

// Readiness: runs every registered check. Checks are added as the service
// gains dependencies.
app.MapHealthChecks("/health/ready");

app.Run();

// Makes Program visible to the integration tests' WebApplicationFactory.
public partial class Program;
