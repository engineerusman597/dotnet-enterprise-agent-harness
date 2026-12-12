using System.Security.Cryptography;
using DotNet.Testcontainers.Builders;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace AgentHarness.IntegrationTests;

public sealed class CommerceFixture : IAsyncLifetime
{
    // Same immutable image as the development stack.
    private const string Image = "mcr.microsoft.com/mssql/server:2022-latest@sha256:cf8f0ab2ebe61feec2eed2629061a07d247f791c2a8ddda74a4ac9f06a291718";
    private readonly string probePassword = "Local9-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    internal string CatalogPassword { get; } = "Local9-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    internal string[] ReportingPasswords { get; } = Enumerable.Range(0, 2).Select(_ => "Local9-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32))).ToArray();
    private readonly MsSqlContainer container;

    public CommerceFixture()
    {
        var adminPassword = "Local9-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        container = new MsSqlBuilder(Image)
            .WithPassword(adminPassword)
            .WithEnvironment("SQLCMDPASSWORD", adminPassword)
            .WithEnvironment("HARNESS_PROBE_PASSWORD", probePassword)
            .WithEnvironment("HARNESS_CATALOG_PASSWORD", CatalogPassword)
            .WithEnvironment("HARNESS_TENANT1_PASSWORD", ReportingPasswords[0])
            .WithEnvironment("HARNESS_TENANT2_PASSWORD", ReportingPasswords[1])
            .WithEnvironment("SQL_HOST", "localhost")
            .WithResourceMapping(DirectoryPath.Of(Path.Combine(AppContext.BaseDirectory, "database")), DirectoryPath.Of("/database"))
            .Build();
    }

    public string Source(bool probe = false)
    {
        var settings = new SqlConnectionStringBuilder(container.GetConnectionString()) { InitialCatalog = "HarnessCommerce" };
        if (probe)
        {
            settings.UserID = "harness_probe";
            settings.Password = probePassword;
        }
        return settings.ConnectionString;
    }

    public async ValueTask InitializeAsync()
    {
        var token = TestContext.Current.CancellationToken;
        await container.StartAsync(token);
        await ProvisionAsync(token);
    }

    public async Task ProvisionAsync(CancellationToken token)
    {
        var init = await container.ExecAsync(["bash", "/database/scripts/init.sh"], token);
        Assert.True(init.ExitCode == 0, init.Stdout + init.Stderr);
    }

    public ValueTask DisposeAsync() => container.DisposeAsync();
}
