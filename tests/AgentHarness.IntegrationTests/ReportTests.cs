using AgentHarness.Infrastructure;
using Microsoft.Data.SqlClient;

namespace AgentHarness.IntegrationTests;

[Trait("Category", "Docker")]
[Collection("Commerce")]
public sealed class ReportTests(CommerceFixture fixture)
{
    [Theory]
    [InlineData(1, 130)]
    [InlineData(2, 100)]
    public async Task SqlPrincipalScopesReportsAndDeniesBaseTables(int tenant, int expected)
    {
        var token = TestContext.Current.CancellationToken;
        var settings = new SqlConnectionStringBuilder(fixture.Source())
        {
            UserID = $"harness_tenant{tenant}",
            Password = fixture.ReportingPasswords[tenant - 1]
        };
        string source = settings.ConnectionString;
        settings.InitialCatalog = "HarnessMetadata";
        var reports = new ReportingTools(source, settings.ConnectionString);
        var result = await reports.ExecuteAsync("SELECT * FROM report.MonthlyCashflow", "2026-11", 5, token);
        Assert.Equal(expected, Assert.Single(result.Rows).Captured);
        await using var db = new SqlConnection(source);
        await db.OpenAsync(token);
        await using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT Email FROM dbo.Customers";
        Assert.Equal(229, (await Assert.ThrowsAsync<SqlException>(() => cmd.ExecuteReaderAsync(token))).Number);
    }
}
