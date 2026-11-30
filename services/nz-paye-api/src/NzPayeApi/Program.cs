using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// Health checks tell Kubernetes whether to restart a pod (liveness)
// or stop sending it traffic (readiness).
builder.Services.AddHealthChecks();

var app = builder.Build();

// Liveness: runs no checks. If the process can answer, it is alive.
// Never check dependencies here, or a dependency outage restarts every pod.
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
});

// Readiness: runs every registered check. Checks are added as the service
// gains dependencies, starting with its tax-rule configuration.
app.MapHealthChecks("/health/ready");

app.Run();