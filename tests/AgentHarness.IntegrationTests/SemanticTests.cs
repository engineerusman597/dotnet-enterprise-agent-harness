using AgentHarness.Infrastructure;
using Microsoft.Data.SqlClient;

namespace AgentHarness.IntegrationTests;

[Trait("Category", "Docker")]
[Collection("Commerce")]
public sealed class SemanticTests(CommerceFixture fixture)
{
    [Fact]
    public async Task CatalogDiscoversChangesAndPreservesReviewHistory()
    {
        var token = TestContext.Current.CancellationToken;
        var connection = new SqlConnectionStringBuilder(fixture.Source())
        {
            UserID = "harness_catalog",
            Password = fixture.CatalogPassword
        };
        string source = connection.ConnectionString;
        connection.InitialCatalog = "HarnessMetadata";
        var catalog = new CatalogRepository(source, connection.ConnectionString);
        var first = await catalog.SyncAsync(token);
        var customers = Assert.Single(first.Entities, x => x.Schema.Name == "[dbo].[Customers]");
        Assert.True(Assert.Single(customers.Schema.Columns, c => c.Name == "Email").Masked);
        var orders = Assert.Single(first.Entities, x => x.Schema.Name == "[dbo].[Orders]");
        var relationship = Assert.Single(orders.Schema.Keys, k => k.Name == "FK_Orders_Customers");
        Assert.Equal("[dbo].[Customers]", relationship.Target);
        Assert.Equal(["TenantId", "CustomerId"], relationship.Parts.Select(p => p.TargetColumn));
        var products = Assert.Single(first.Entities, e => e.Schema.Label == "Products");
        Assert.Equal("inferred", products.Definition.Status);
        Assert.NotNull(Assert.Single(first.Entities, e => e.Schema.Name == "[dbo].[MonthlyCashflow]").Definition.Metric);
        var reviewed = await catalog.ApproveAsync(first.Version, products.Schema.Name, "Sellable catalog goods.",
            ["merchandise"], null, "fixture-reviewer", token);
        await Assert.ThrowsAsync<InvalidOperationException>(() => catalog.ApproveAsync(first.Version, products.Schema.Name,
            "Stale edit", [], null, "fixture-reviewer", token));

        await using var admin = new SqlConnection(fixture.Source());
        await admin.OpenAsync(token);
        await using var ddl = admin.CreateCommand();
        ddl.CommandText = "ALTER TABLE dbo.Products ADD ShelfLabel nvarchar(20) NULL";
        await ddl.ExecuteNonQueryAsync(token);
        var repeated = await Task.WhenAll(catalog.SyncAsync(token), catalog.SyncAsync(token));
        Assert.All(repeated, v => Assert.Equal(reviewed.Version + 1, v.Version));
        var updated = repeated[0];
        Assert.Contains(updated.Changes, c => c.Entity == products.Schema.Name && c.Member == "ShelfLabel" && c.Kind == "column-added");
        Assert.Equal("needs-review", Assert.Single(updated.Entities, e => e.Schema.Label == "Products").Definition.Status);
        Assert.Equal("approved", Assert.Single((await catalog.ReadAsync(reviewed.Version, token))!.Entities,
            e => e.Schema.Label == "Products").Definition.Status);
        ddl.CommandText = "ALTER TABLE dbo.Products ALTER COLUMN ShelfLabel nvarchar(40) NULL";
        await ddl.ExecuteNonQueryAsync(token);
        Assert.Contains((await catalog.SyncAsync(token)).Changes, c => c.Kind == "column-changed" && c.Member == "ShelfLabel");
        ddl.CommandText = "ALTER TABLE dbo.Products DROP COLUMN ShelfLabel";
        await ddl.ExecuteNonQueryAsync(token);
        Assert.Contains((await catalog.SyncAsync(token)).Changes, c => c.Kind == "column-removed" && c.Member == "ShelfLabel");

        await using var restricted = new SqlConnection(source);
        await restricted.OpenAsync(token);
        await using var data = restricted.CreateCommand();
        data.CommandText = "SELECT Email FROM dbo.Customers";
        Assert.Equal(229, (await Assert.ThrowsAsync<SqlException>(() => data.ExecuteReaderAsync(token))).Number);
    }
}
