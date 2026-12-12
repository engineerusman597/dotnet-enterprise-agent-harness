using System.Text.Json;
using AgentHarness.Runtime;

namespace AgentHarness.UnitTests;

public sealed class RuntimeTests
{
    private sealed class Model(ModelMove move) : IAgentModel
    {
        public string Name => "Test";
        public Task<ModelMove> NextAsync(string prompt, IReadOnlyList<ToolSpec> tools, IReadOnlyList<Exchange> context,
            int maxOutputTokens, CancellationToken token) => Task.FromResult(move);
    }

    private sealed class Gate : IApprovalGate
    {
        public bool RequiresApproval(ToolCall call) => true;
    }

    private sealed class Tools : IToolSession
    {
        public int Calls { get; private set; }
        public IReadOnlyList<ToolSpec> ToolsAvailable { get; } = [new("read", "test", JsonSerializer.SerializeToElement(new { }))];
        IReadOnlyList<ToolSpec> IToolSession.Tools => ToolsAvailable;
        public Task<JsonElement> InvokeAsync(ToolCall call, CancellationToken token)
        {
            Calls++;
            return Task.FromResult(JsonSerializer.SerializeToElement(new { status = "ok" }));
        }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    [Theory]
    [InlineData("write", 1, false, "denied", 0)]
    [InlineData("read", 5, true, "approval_required", 0)]
    [InlineData("read", 200, false, "budget_exhausted", 0)]
    [InlineData("read", 1, false, "budget_exhausted", 1)]
    public async Task EnforcesPolicyBeforeDispatch(string name, int usage, bool approval, string expected, int calls)
    {
        await using var tools = new Tools();
        var model = new Model(new(null, new("id", name, []), usage));
        var runtime = new AgentRuntime(model, approval ? new Gate() : null);
        var result = await runtime.ExecuteAsync("test", tools, new(1, 100, 5), TestContext.Current.CancellationToken);
        Assert.Equal(expected, result.Status);
        Assert.Equal(calls, tools.Calls);
        Assert.Equal(usage, result.Tokens);
    }
}
