using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AgentHarness.Application;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace AgentHarness.UnitTests;

public sealed class ApiFoundationTests
{
    // Local port 1 is deliberately unreachable. These tests require no database.
    private const string OfflineSource = "Server=tcp:127.0.0.1,1;Database=HarnessCommerce;Integrated Security=true;Connect Timeout=1;ConnectRetryCount=0";

    private static WebApplicationFactory<Program> Host(string source = OfflineSource, string environment = "Development") =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(web =>
        {
            web.UseEnvironment(environment);
            web.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["SourceDatabase:ConnectionString"] = source }));
        });

    [Fact]
    public async Task InfoReportsOnlyPublicVersionDetails()
    {
        await using var factory = Host();
        using var client = factory.CreateClient();
        var info = await client.GetFromJsonAsync<SystemInfo>("/api/v1/system/info", TestContext.Current.CancellationToken);
        Assert.Equal(SystemInfo.Current, info);
    }

    [Fact]
    public async Task LivenessSurvivesDependencyOutageAndReadinessReports503()
    {
        await using var factory = Host();
        using var client = factory.CreateClient();
        var token = TestContext.Current.CancellationToken;
        Assert.Equal("Healthy", await client.GetStringAsync("/health/live", token));
        using var response = await client.GetAsync("/health/ready", token);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(token);
        Assert.Equal(503, body.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("traceId").GetString()));
        Assert.DoesNotContain("127.0.0.1", body.GetRawText());
    }

    [Theory]
    [InlineData("")]
    [InlineData("unexpected")]
    [InlineData("Server=sample")]
    [InlineData("Database=HarnessCommerce")]
    public async Task InvalidSourceConfigurationStopsStartup(string source)
    {
        await using var factory = Host(source);
        Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
    }

    [Theory]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Production", HttpStatusCode.NotFound)]
    public async Task OpenApiFollowsEnvironment(string environment, HttpStatusCode expected)
    {
        await using var factory = Host(environment: environment);
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);
        Assert.Equal(expected, response.StatusCode);
        if (response.IsSuccessStatusCode)
        {
            var document = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
            Assert.True(document.GetProperty("paths").TryGetProperty("/api/v1/system/info", out _));
        }
    }

    [Fact]
    public async Task RegistersTheCommerceReadinessCheck()
    {
        await using var factory = Host();
        var options = factory.Services.GetRequiredService<IOptions<HealthCheckServiceOptions>>();
        var registration = Assert.Single(options.Value.Registrations);
        Assert.Contains("ready", registration.Tags);
        Assert.Equal("commerce-source", registration.Name);
    }
}
