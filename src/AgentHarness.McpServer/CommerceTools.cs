using System.ComponentModel;
using System.Diagnostics;
using AgentHarness.Infrastructure;
using AgentHarness.Semantic;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

internal sealed record ToolReply<T>(string Status, T? Data);
internal sealed record EntitySummary(string Entity, string Kind, BusinessDefinition Definition);
internal sealed record Relationship(string From, SourceKey Key);

[McpServerToolType]
internal sealed class CommerceTools(ReportingTools tools, ILogger<CommerceTools> logger)
{
    [McpServerTool(Name = "discover_schema", ReadOnly = true, UseStructuredContent = true)]
    [Description("List business tables and views in the current semantic catalog.")]
    public Task<ToolReply<EntitySummary[]>> Discover(CancellationToken token) =>
        Run("discover_schema", async ct => Business(await tools.CatalogAsync(null, ct)).Select(Summarize).ToArray(), token);

    [McpServerTool(Name = "get_entity_metadata", ReadOnly = true, UseStructuredContent = true)]
    [Description("Return ordered columns, keys and business definitions for one qualified business entity.")]
    public Task<ToolReply<CatalogEntity>> Entity(string entity, CancellationToken token) =>
        Run("get_entity_metadata", async ct => Find(await tools.CatalogAsync(null, ct), entity), token);

    [McpServerTool(Name = "find_relationships", ReadOnly = true, UseStructuredContent = true)]
    [Description("Find incoming and outgoing foreign keys, including composite key pairs.")]
    public Task<ToolReply<Relationship[]>> Relationships(string entity, CancellationToken token) =>
        Run("find_relationships", async ct =>
        {
            var catalog = await tools.CatalogAsync(null, ct);
            string name = Find(catalog, entity).Schema.Name;
            return Business(catalog).SelectMany(e => e.Schema.Keys.Where(k => k.Kind == "Foreign" &&
                (e.Schema.Name == name || k.Target == name)).Select(k => new Relationship(e.Schema.Name, k))).ToArray();
        }, token);

    [McpServerTool(Name = "search_business_context", ReadOnly = true, UseStructuredContent = true)]
    [Description("Search entity names, aliases and business descriptions; includes provenance and review status.")]
    public Task<ToolReply<EntitySummary[]>> Search(string query, CancellationToken token) =>
        Run("search_business_context", async ct =>
        {
            if (string.IsNullOrWhiteSpace(query) || query.Length > 128) throw new ArgumentException();
            return Business(await tools.CatalogAsync(null, ct)).Where(e =>
                string.Join(' ', e.Definition.Synonyms.Append(e.Schema.Label).Append(e.Definition.Description))
                    .Contains(query, StringComparison.OrdinalIgnoreCase)).Take(25).Select(Summarize).ToArray();
        }, token);

    [McpServerTool(Name = "validate_sql", ReadOnly = true, UseStructuredContent = true)]
    [Description("Validate the supported SELECT * FROM report.View grammar without running a query.")]
    public Task<ToolReply<QueryValidation>> Validate(string sql, CancellationToken token) =>
        Run("validate_sql", _ => Task.FromResult(ReportingTools.Validate(sql)), token);

    [McpServerTool(Name = "execute_readonly_query", ReadOnly = true, UseStructuredContent = true)]
    [Description("Read a bounded tenant report. Views are report.CategorySales, report.MonthlyCashflow and report.LowStock. Monthly reports accept YYYY-MM.")]
    public Task<ToolReply<ReportResult>> Query(string sql, string? month = null, int limit = 25, CancellationToken token = default) =>
        Run("execute_readonly_query", ct => tools.ExecuteAsync(sql, month, limit, ct), token);

    [McpServerTool(Name = "get_business_metrics", ReadOnly = true, UseStructuredContent = true)]
    [Description("List proposed and reviewed metric definitions with their provenance.")]
    public Task<ToolReply<EntitySummary[]>> Metrics(CancellationToken token) =>
        Run("get_business_metrics", async ct => Business(await tools.CatalogAsync(null, ct))
            .Where(e => e.Definition.Metric != null).Select(Summarize).ToArray(), token);

    [McpServerTool(Name = "get_schema_changes", ReadOnly = true, UseStructuredContent = true)]
    [Description("Return changes published in a catalog version. Omit version for the latest revision.")]
    public Task<ToolReply<CatalogChange[]>> Changes(int? version = null, CancellationToken token = default) =>
        Run("get_schema_changes", async ct => (await tools.CatalogAsync(version, ct)).Changes
            .Where(x => Visible(x.Entity)).ToArray(), token);

    private static bool Visible(string name) => name.StartsWith("[dbo].", StringComparison.Ordinal) && name != "[dbo].[SampleVersion]";
    private static IEnumerable<CatalogEntity> Business(CatalogVersion catalog) => catalog.Entities.Where(e => Visible(e.Schema.Name));
    private static EntitySummary Summarize(CatalogEntity entity) => new(entity.Schema.Name, entity.Schema.Kind, entity.Definition);
    private static CatalogEntity Find(CatalogVersion catalog, string entity) => Business(catalog)
        .SingleOrDefault(e => e.Schema.Name == entity) ?? throw new ArgumentException();

    private async Task<ToolReply<T>> Run<T>(string name, Func<CancellationToken, Task<T>> execute, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));
        long started = Stopwatch.GetTimestamp();
        var status = "failed";
        try
        {
            timeout.Token.ThrowIfCancellationRequested();
            var data = await execute(timeout.Token);
            status = "ok";
            return new(status, data);
        }
        catch (ArgumentException) { status = "invalid_request"; }
        catch (SqlException ex) when (ex.Number == 229) { status = "forbidden"; }
        catch (SqlException) { status = "source_unavailable"; }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { status = "timeout"; }
        finally
        {
            logger.LogInformation("Tool {Tool} finished {Status} in {ElapsedMs}ms", name, status, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
        return new(status, default);
    }
}
