using System.Diagnostics;
using AgentHarness.Api;
using AgentHarness.Application;
using AgentHarness.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();
builder.Services.AddSourceDatabase(builder.Configuration);
builder.Services.AddOpenApi();
builder.AddAgent();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["traceId"] = Activity.Current?.TraceId.ToString()
        ?? context.HttpContext.TraceIdentifier);

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapAgent();
app.MapGet("/api/v1/system/info", () => SystemInfo.Current).WithName("GetSystemInfo");
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready"),
    ResponseWriter = (context, report) => report.Status == HealthStatus.Healthy
        ? context.Response.WriteAsync("Healthy", context.RequestAborted)
        : Results.Problem(statusCode: 503, title: "Commerce source unavailable").ExecuteAsync(context)
});

app.Run();

public partial class Program;
