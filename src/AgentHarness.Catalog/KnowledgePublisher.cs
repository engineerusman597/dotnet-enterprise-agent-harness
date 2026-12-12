using AgentHarness.Infrastructure;
using Microsoft.Data.SqlClient;

internal sealed class KnowledgePublisher(CatalogRepository catalog, KnowledgeIndex index, string metadata, string root)
{
    public async Task<IndexResult[]> PublishAsync(CancellationToken token)
    {
        await using var db = new SqlConnection(metadata);
        await db.OpenAsync(token);
        await using var transaction = (SqlTransaction)await db.BeginTransactionAsync(token);
        await using var command = db.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DECLARE @r int;
            EXEC @r=sys.sp_getapplock @Resource='knowledge/publication',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
            IF @r<0 THROW 51306,'Knowledge publication busy.',1;
            """;
        await command.ExecuteNonQueryAsync(token);
        var version = await catalog.ReadAsync(null, token) ?? throw new InvalidOperationException("Publish catalog first.");
        var results = new List<IndexResult>();
        foreach (var tenant in new[] { 1, 2 })
            results.Add(await index.IndexAsync(tenant, KnowledgeIndex.ReadDocuments(root, tenant, version), token));
        await transaction.CommitAsync(token);
        return results.ToArray();
    }
}
