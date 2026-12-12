using System.Diagnostics;
using System.Text.Json;

namespace AgentHarness.Runtime;

public sealed record ToolSpec(string Name, string Description, JsonElement Schema);
public sealed record ToolCall(string Id, string Name, Dictionary<string, object?> Arguments);
public sealed record Exchange(ToolCall Call, JsonElement Result);
public sealed record ModelMove(string? Answer, ToolCall? Call, long Tokens);
public sealed record AgentEvent(string Action, string? Tool, string Outcome, long ElapsedMs, long? DurationMs = null, string? Detail = null);
public sealed record AgentResult(string Status, string Answer, string Provider, long Tokens, long ElapsedMs, List<AgentEvent> Events);
public sealed record AgentRequest(string Prompt, Guid? SessionId = null, RunBudget? Budget = null);
public sealed record RunEntry(Guid Id, Guid SessionId, DateTimeOffset At, string Prompt, AgentResult Result);
public sealed record AgentSettings(string Provider, RunBudget DefaultBudget);
public sealed record RunBudget(int Steps = 6, int Tokens = 16000, int Seconds = 40);

public interface IAgentModel
{
    string Name { get; }
    Task<ModelMove> NextAsync(string prompt, IReadOnlyList<ToolSpec> tools, IReadOnlyList<Exchange> context,
        int maxOutputTokens, CancellationToken token);
}

public interface IToolSession : IAsyncDisposable
{
    IReadOnlyList<ToolSpec> Tools { get; }
    Task<JsonElement> InvokeAsync(ToolCall call, CancellationToken token);
}

public interface IApprovalGate
{
    bool RequiresApproval(ToolCall call);
}

public sealed class AgentRuntime(IAgentModel model, IApprovalGate? approval = null)
{
    public async Task<AgentResult> ExecuteAsync(string prompt, IToolSession session, RunBudget budget, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(prompt) || prompt.Length > 6000 || budget.Steps is < 1 or > 12 ||
            budget.Tokens is < 1 or > 32000 || budget.Seconds is < 1 or > 60) throw new ArgumentException("Invalid run or budget.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(budget.Seconds));
        var ct = timeout.Token;
        var timer = Stopwatch.StartNew();
        var trace = new List<AgentEvent>();
        var context = new List<Exchange>();
        var permitted = session.Tools.Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
        long tokens = 0;
        AgentResult End(string status, string answer) => new(status, answer, model.Name, tokens, timer.ElapsedMilliseconds, trace);
        try
        {
            for (int step = 0; step < budget.Steps; step++)
            {
                ct.ThrowIfCancellationRequested();
                int remaining = checked((int)(budget.Tokens - tokens));
                if (remaining <= 0) return End("budget_exhausted", "Token limit reached.");
                ModelMove move;
                try
                {
                    move = await model.NextAsync(prompt, session.Tools, context, Math.Min(remaining, 768), ct);
                }
                catch (HttpRequestException) when (step == 0)
                {
                    trace.Add(new("model", null, "retry", timer.ElapsedMilliseconds));
                    await Task.Delay(TimeSpan.FromMilliseconds(150), ct);
                    move = await model.NextAsync(prompt, session.Tools, context, Math.Min(remaining, 768), ct);
                }
                if (move.Tokens < 0) throw new InvalidOperationException("Invalid provider usage.");
                tokens += move.Tokens;
                trace.Add(new("model", null, "response", timer.ElapsedMilliseconds));
                if (tokens > budget.Tokens) return End("budget_exhausted", "Provider usage exceeded the remaining budget.");
                if (move.Call is not { } call) return End("completed", move.Answer ?? "");
                if (!permitted.Contains(call.Name))
                {
                    trace.Add(new("policy", call.Name, "denied", timer.ElapsedMilliseconds));
                    return End("denied", "The requested capability is outside this session.");
                }
                if (approval?.RequiresApproval(call) == true)
                {
                    trace.Add(new("policy", call.Name, "approval_required", timer.ElapsedMilliseconds));
                    return End("approval_required", "This action requires operator approval.");
                }
                trace.Add(new("policy", call.Name, "allowed", timer.ElapsedMilliseconds));
                long started = timer.ElapsedMilliseconds;
                JsonElement result = await session.InvokeAsync(call, ct);
                string status = result.TryGetProperty("status", out var s) ? s.GetString() ?? "failed" : "failed";
                trace.Add(new("tool", call.Name, status, timer.ElapsedMilliseconds, timer.ElapsedMilliseconds - started,
                    $"Arguments: {string.Join(", ", call.Arguments.Keys)}. Response: {result.GetRawText().Length} characters."));
                if (status != "ok") return End("tool_error", $"Tool returned {status}.");
                if (result.GetRawText().Length > 48000) return End("budget_exhausted", "Tool result exceeded the context limit.");
                context.Add(new(call, result));
            }
            return End("budget_exhausted", "Model step limit reached.");
        }
        catch (OperationCanceledException) { return End(token.IsCancellationRequested ? "cancelled" : "timeout", "Execution stopped."); }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            trace.Add(new("failure", null, ex.GetType().Name, timer.ElapsedMilliseconds));
            return End("failed", "The provider or tool service could not complete this run.");
        }
    }
}
