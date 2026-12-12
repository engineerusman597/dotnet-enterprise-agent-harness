using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace AgentHarness.Infrastructure;

public sealed class SourceDatabase
{
    public string ConnectionString { get; set; } = "";

    internal bool IsConfigured()
    {
        try
        {
            var settings = new SqlConnectionStringBuilder(ConnectionString);
            return !string.IsNullOrWhiteSpace(settings.DataSource)
                && !string.IsNullOrWhiteSpace(settings.InitialCatalog);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}

public static class SourceDatabaseRegistration
{
    public static void AddSourceDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SourceDatabase>().Bind(configuration.GetSection("SourceDatabase"))
            .Validate(options => options.IsConfigured(), "Configure the source database server and catalog.")
            .ValidateOnStart();

        services.AddHealthChecks().AddCheck<SourceReadiness>("commerce-source",
            tags: ["ready"], timeout: TimeSpan.FromSeconds(4));
    }
}

internal sealed class SourceReadiness(IOptions<SourceDatabase> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = new SqlConnection(options.Value.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT Version FROM dbo.SampleVersion WHERE Version = 1";
            command.CommandTimeout = 3;
            return await command.ExecuteScalarAsync(cancellationToken) is int version && version == 1
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Sample version unavailable.");
        }
        catch (SqlException)
        {
            return HealthCheckResult.Unhealthy("Commerce source unavailable.");
        }
    }
}
