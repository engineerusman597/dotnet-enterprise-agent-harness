using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace AgentHarness.IntegrationTests;

[Trait("Category", "Docker")]
public sealed class CommerceTests(CommerceFixture database) : IClassFixture<CommerceFixture>
{
    [Fact]
    public async Task ProvisioningCanRunTwiceWithIdenticalMetrics()
    {
        var token = TestContext.Current.CancellationToken;
        await database.ProvisionAsync(token);
        await using var connection = new SqlConnection(database.Source());
        await connection.OpenAsync(token);
        await using var command = connection.CreateCommand();
        command.CommandText = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory,
            "database", "scripts", "validate.sql"), token);
        await command.ExecuteNonQueryAsync(token);
    }

    [Fact]
    public async Task CrossTenantCustomerRelationshipFailsAtTheForeignKey()
    {
        var token = TestContext.Current.CancellationToken;
        await using var connection = new SqlConnection(database.Source());
        await connection.OpenAsync(token);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(token);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        // Customer 3 exists only in tenant 2.
        command.CommandText = """
            INSERT dbo.Orders (TenantId, OrderId, CustomerId, OrderedAt, Status)
            VALUES (1, 999, 3, '20261101', 'Pending')
            """;
        var error = await Assert.ThrowsAsync<SqlException>(() => command.ExecuteNonQueryAsync(token));
        Assert.Equal(547, error.Number);
        Assert.Contains("FK_Orders_Customers", error.Message);
    }

    [Fact]
    public async Task ProbeCanReadVersionButCannotReadCustomerEmails()
    {
        var token = TestContext.Current.CancellationToken;
        await using var connection = new SqlConnection(database.Source(probe: true));
        await connection.OpenAsync(token);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Version FROM dbo.SampleVersion";
        Assert.Equal(1, await command.ExecuteScalarAsync(token));
        command.CommandText = "SELECT Email FROM dbo.Customers";
        var error = await Assert.ThrowsAsync<SqlException>(() => command.ExecuteReaderAsync(token));
        Assert.Equal(229, error.Number);
    }

    [Fact]
    public async Task ApiIsReadyAgainstProvisionedSourceUsingProbeAccount()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(web =>
            web.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["SourceDatabase:ConnectionString"] = database.Source(probe: true) })));
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
