using System.Text.Json;
using AgentHarness.Infrastructure;
using AgentHarness.Runtime;

namespace AgentHarness.Api;

internal sealed class KnowledgeSession(IToolSession inner, KnowledgeIndex index, int tenant) : IToolSession
{
    public IReadOnlyList<ToolSpec> Tools { get; } = [.. inner.Tools, new("search_knowledge",
        "Retrieve cited passages from this tenant's business documents and semantic catalog.",
        JsonSerializer.SerializeToElement(new { type = "object", properties = new { query = new { type = "string" } }, required = new[] { "query" } }))];

    public async Task<JsonElement> InvokeAsync(ToolCall call, CancellationToken token)
    {
        if (call.Name != "search_knowledge") return await inner.InvokeAsync(call, token);
        var query = call.Arguments.GetValueOrDefault("query")?.ToString();
        if (string.IsNullOrWhiteSpace(query) || query.Length > 512) return JsonSerializer.SerializeToElement(new { status = "invalid_request" });
        var evidence = await index.SearchAsync(tenant, query, 4, token);
        return JsonSerializer.SerializeToElement(new { status = "ok", data = evidence }, JsonSerializerOptions.Web);
    }

    public ValueTask DisposeAsync() => inner.DisposeAsync();
}
