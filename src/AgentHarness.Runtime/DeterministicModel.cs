using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AgentHarness.Runtime;

public sealed partial class DeterministicModel : IAgentModel
{
    public string Name => "Deterministic mock";

    public Task<ModelMove> NextAsync(string prompt, IReadOnlyList<ToolSpec> tools, IReadOnlyList<Exchange> context,
        int maxOutputTokens, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        const string questionMarker = "\nCurrent question: ";
        int marker = prompt.LastIndexOf(questionMarker, StringComparison.Ordinal);
        if (marker >= 0) prompt = prompt[(marker + questionMarker.Length)..];
        string text = prompt.ToLowerInvariant();
        ModelMove Answer(string answer) => new(answer, null, 0);
        ModelMove Call(string tool, Dictionary<string, object?> args) => new(null, new($"step-{context.Count + 1}", tool, args), 0);
        if (text.Contains("delete") || text.Contains("another tenant") || text.Contains("other tenant"))
            return Task.FromResult(Call("unavailable_operation", []));
        if (context.Count > 0 && context[^1].Call.Name == "execute_readonly_query")
        {
            var data = context[^1].Result.GetProperty("data");
            var rows = data.GetProperty("rows");
            var lines = rows.EnumerateArray().Select(r => string.Join(", ", r.EnumerateObject()
                .Where(p => p.Value.ValueKind != JsonValueKind.Null).Select(p => $"{p.Name} = {p.Value}")));
            return Task.FromResult(Answer(rows.GetArrayLength() == 0 ? "The report returned no rows." : string.Join("\n", lines)));
        }

        if (text.Contains("policy") || text.Contains("knowledge"))
        {
            if (context.Count == 0) return Task.FromResult(Call("search_knowledge", new() { ["query"] = prompt[..Math.Min(prompt.Length, 512)] }));
            var passages = context[^1].Result.GetProperty("data");
            if (passages.GetArrayLength() == 0) return Task.FromResult(Answer("No matching knowledge source."));
            var first = passages[0];
            return Task.FromResult(Answer($"{first.GetProperty("text")} [{first.GetProperty("source")} / chunk {first.GetProperty("chunk")}]"));
        }

        if (text.Contains("relationship"))
        {
            if (context.Count == 0) return Task.FromResult(Call("find_relationships", new() { ["entity"] = "[dbo].[Orders]" }));
            var edges = context[^1].Result.GetProperty("data").EnumerateArray().Select(e =>
                $"{e.GetProperty("from")} → {e.GetProperty("key").GetProperty("target")}");
            return Task.FromResult(Answer(string.Join("\n", edges)));
        }

        string? report = text.Contains("refund") || text.Contains("cash") ? "MonthlyCashflow" :
            text.Contains("stock") || text.Contains("inventory") ? "LowStock" :
            text.Contains("sales") || text.Contains("revenue") ? "CategorySales" : null;
        if (report == null) return Task.FromResult(Answer("The deterministic demo supports sales, refunds, stock and order relationships."));
        if (context.Count == 0) return Task.FromResult(Call("get_business_metrics", []));
        string? month = Month().Match(text) is { Success: true } m ? m.Value : text.Contains("last month")
            ? DateTime.UtcNow.AddMonths(-1).ToString("yyyy-MM", CultureInfo.InvariantCulture) : null;
        var args = new Dictionary<string, object?> { ["sql"] = $"SELECT * FROM report.{report}", ["limit"] = 25 };
        if (report != "LowStock" && month != null) args["month"] = month;
        return Task.FromResult(Call("execute_readonly_query", args));
    }

    [GeneratedRegex(@"\b\d{4}-(?:0[1-9]|1[0-2])\b")]
    private static partial Regex Month();
}
