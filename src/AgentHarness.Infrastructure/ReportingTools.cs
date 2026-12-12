using System.Data;
using System.Text.Json;
using AgentHarness.Semantic;
using Microsoft.Data.SqlClient;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace AgentHarness.Infrastructure;

public sealed record QueryValidation(bool Allowed, string? Report);
public sealed record ReportRow(string Label, decimal? Sales = null, decimal? Captured = null, decimal? Refunded = null,
    decimal? RefundPercent = null, int? OnHand = null, int? ReorderPoint = null);
public sealed record ReportResult(string Report, ReportRow[] Rows);

public sealed class ReportingTools(string source, string metadata)
{
    private readonly CatalogRepository catalog = new(source, metadata);
    public async Task<CatalogVersion> CatalogAsync(int? version, CancellationToken token) =>
        await catalog.ReadAsync(version, token) ?? throw new ArgumentException("Requested catalog version unavailable.");

    public static QueryValidation Validate(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql) || sql.Length > 512) return new(false, null);
        var parser = new TSql160Parser(true);
        var tree = parser.Parse(new StringReader(sql), out var errors);
        if (errors.Count != 0 || tree is not TSqlScript { Batches: [{ Statements: [SelectStatement] }] })
            return new(false, null);
        var tokens = tree.ScriptTokenStream.Where(t => t.TokenType is not (TSqlTokenType.WhiteSpace or TSqlTokenType.EndOfFile))
            .Select(t => t.Text).ToList();
        if (tokens.LastOrDefault() == ";") tokens.RemoveAt(tokens.Count - 1);
        foreach (var name in new[] { "CategorySales", "MonthlyCashflow", "LowStock" })
        {
            if (tokens.SequenceEqual(["SELECT", "*", "FROM", "report", ".", name], StringComparer.OrdinalIgnoreCase))
                return new(true, name);
        }
        return new(false, null);
    }

    public async Task<ReportResult> ExecuteAsync(string sql, string? month, int limit, CancellationToken token)
    {
        var validation = Validate(sql);
        if (!validation.Allowed) throw new ArgumentException("Only SELECT * FROM an authorized report view is supported.");
        if (limit is < 1 or > 100) throw new ArgumentException("Limit must be between 1 and 100.");
        DateOnly? start = null;
        if (month != null)
        {
            if (validation.Report == "LowStock" || !DateOnly.TryParseExact(month + "-01", "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var date))
                throw new ArgumentException("Use a valid YYYY-MM month on a monthly report.");
            start = date;
        }
        await using var db = new SqlConnection(source);
        await db.OpenAsync(token);
        await using var cmd = db.CreateCommand();
        cmd.CommandTimeout = 5;
        cmd.Parameters.Add("@limit", SqlDbType.Int).Value = limit;
        cmd.Parameters.Add("@month", SqlDbType.Date).Value = (object?)start?.ToDateTime(TimeOnly.MinValue) ?? DBNull.Value;
        cmd.CommandText = validation.Report switch
        {
            "CategorySales" => "SELECT TOP (@limit) CONCAT(CONVERT(char(7),SalesMonth,126), ' ', CategoryName),NetLineSales FROM report.CategorySales WHERE @month IS NULL OR SalesMonth=@month ORDER BY SalesMonth DESC,NetLineSales DESC,CategoryName",
            "MonthlyCashflow" => "SELECT TOP (@limit) CONVERT(char(7),CashMonth,126),Captured,Refunded,RefundPercent FROM report.MonthlyCashflow WHERE @month IS NULL OR CashMonth=@month ORDER BY CashMonth DESC",
            _ => "SELECT TOP (@limit) CONCAT(WarehouseId, '/', Sku),OnHand,ReorderPoint FROM report.LowStock ORDER BY WarehouseId,Sku"
        };
        await using var reader = await cmd.ExecuteReaderAsync(token);
        var rows = new List<ReportRow>();
        while (await reader.ReadAsync(token))
        {
            rows.Add(validation.Report switch
            {
                "CategorySales" => new(reader.GetString(0), Sales: reader.GetDecimal(1)),
                "MonthlyCashflow" => new(reader.GetString(0), Captured: reader.GetDecimal(1), Refunded: reader.GetDecimal(2),
                    RefundPercent: reader.IsDBNull(3) ? null : reader.GetDecimal(3)),
                _ => new(reader.GetString(0), OnHand: reader.GetInt32(1), ReorderPoint: reader.GetInt32(2))
            });
        }
        return new(validation.Report!, rows.ToArray());
    }
}
