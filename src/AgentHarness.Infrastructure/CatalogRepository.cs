using System.Data;
using System.Text;
using System.Text.Json;
using AgentHarness.Semantic;
using Microsoft.Data.SqlClient;

namespace AgentHarness.Infrastructure;

public sealed class CatalogRepository(string sourceConnection, string metadataConnection)
{
    private static readonly string DiscoverySql = LoadSql();

    private static string LoadSql()
    {
        using var stream = typeof(CatalogRepository).Assembly.GetManifestResourceStream("AgentHarness.Infrastructure.Discovery.sql")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public async Task<CatalogVersion?> ReadAsync(int? version, CancellationToken token)
    {
        await using var db = new SqlConnection(metadataConnection);
        await db.OpenAsync(token);
        return await ReadAsync(db, null, version, token);
    }

    public async Task<CatalogRevision[]> HistoryAsync(CancellationToken token)
    {
        await using var db = new SqlConnection(metadataConnection);
        await db.OpenAsync(token);
        await using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT TOP (100) Version, CONVERT(datetimeoffset,JSON_VALUE(Document,'$.Created')), JSON_QUERY(Document,'$.Changes') FROM dbo.CatalogVersions ORDER BY Version DESC";
        await using var rows = await cmd.ExecuteReaderAsync(token);
        var revisions = new List<CatalogRevision>();
        while (await rows.ReadAsync(token))
            revisions.Add(new(rows.GetInt32(0), rows.GetDateTimeOffset(1), JsonSerializer.Deserialize<CatalogChange[]>(rows.GetString(2))!));
        return revisions.ToArray();
    }

    public Task<CatalogVersion> SyncAsync(CancellationToken token) => PublishAsync(async current =>
    {
        await using var source = new SqlConnection(sourceConnection);
        await source.OpenAsync(token);
        await using var command = source.CreateCommand();
        command.CommandText = DiscoverySql;
        var json = new StringBuilder();
        await using var rows = await command.ExecuteReaderAsync(token);
        while (await rows.ReadAsync(token)) json.Append(rows.GetString(0));
        var entities = JsonSerializer.Deserialize<SourceEntity[]>(json.Length == 0 ? "[]" : json.ToString())!;
        return CatalogBuilder.Synchronize(current, entities);
    }, token);

    public Task<CatalogVersion> ApproveAsync(int version, string entity, string description, string[] synonyms,
        string? metric, string reviewer, CancellationToken token) => PublishAsync(current =>
            Task.FromResult(CatalogBuilder.Review(current ?? throw new InvalidOperationException("Synchronize first."),
                version, entity, description, synonyms, metric, reviewer)), token);

    private async Task<CatalogVersion> PublishAsync(Func<CatalogVersion?, Task<CatalogVersion>> build, CancellationToken token)
    {
        await using var db = new SqlConnection(metadataConnection);
        await db.OpenAsync(token);
        await using var transaction = (SqlTransaction)await db.BeginTransactionAsync(token);
        await using var command = db.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DECLARE @result int;
            EXEC @result=sys.sp_getapplock @Resource='catalog/publication', @LockMode='Exclusive',
                @LockOwner='Transaction', @LockTimeout=10000;
            IF @result < 0 THROW 51301, 'Catalog publication busy.', 1;
            """;
        await command.ExecuteNonQueryAsync(token);
        var current = await ReadAsync(db, transaction, null, token);
        var next = await build(current);
        if (next.Version != current?.Version)
        {
            command.CommandText = "INSERT dbo.CatalogVersions (Version, Document) VALUES (@version, @document)";
            command.Parameters.Add("@version", SqlDbType.Int).Value = next.Version;
            command.Parameters.Add("@document", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(next);
            await command.ExecuteNonQueryAsync(token);
        }
        await transaction.CommitAsync(token);
        return next;
    }

    private static async Task<CatalogVersion?> ReadAsync(SqlConnection db, SqlTransaction? transaction,
        int? version, CancellationToken token)
    {
        await using var command = db.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT TOP (1) Document FROM dbo.CatalogVersions WHERE @version IS NULL OR Version=@version ORDER BY Version DESC";
        command.Parameters.Add("@version", SqlDbType.Int).Value = (object?)version ?? DBNull.Value;
        return await command.ExecuteScalarAsync(token) is string json ? JsonSerializer.Deserialize<CatalogVersion>(json) : null;
    }
}
