using AgentHarness.Infrastructure;
using Microsoft.Data.SqlClient;

namespace AgentHarness.IntegrationTests;

[Trait("Category", "Docker")]
[Collection("Commerce")]
public sealed class ReportTests(CommerceFixture fixture)
{
    [Fact]
    public async Task BaseTableRowFilterAndMaskApplyEvenWithAColumnGrant()
    {
        var token = TestContext.Current.CancellationToken;
        await using var db = new SqlConnection(fixture.Source());
        await db.OpenAsync(token);
        await using var tx = (SqlTransaction)await db.BeginTransactionAsync(token);
        await using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            SELECT COUNT(*) FROM sys.security_predicates
            WHERE object_id = OBJECT_ID('report.TenantIsolation') AND predicate_type_desc = 'FILTER'
            """;
        Assert.Equal(18, await cmd.ExecuteScalarAsync(token));
        cmd.CommandText = """
            GRANT SELECT ON dbo.Customers(TenantId, Email) TO harness_tenant1;
            EXECUTE AS USER = 'harness_tenant1';
            SELECT TenantId, Email FROM dbo.Customers WHERE Email IS NOT NULL;
            """;
        await using (var rows = await cmd.ExecuteReaderAsync(token))
        {
            Assert.True(rows.HasRows);
            while (await rows.ReadAsync(token))
            {
                Assert.Equal(1, rows.GetInt32(0));
                Assert.Equal("xxxx", rows.GetString(1));
            }
        }
        cmd.CommandText = "REVERT";
        await cmd.ExecuteNonQueryAsync(token);
        await tx.RollbackAsync(token);
    }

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
