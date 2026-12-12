using Microsoft.AspNetCore.Components;

namespace AgentHarness.Web.Components;

public abstract class WorkspacePage : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource lifetime = new();
    [Inject] protected WorkspaceClient Client { get; set; } = default!;
    protected string? Error { get; private set; }

    protected async Task Load(Func<CancellationToken, Task> work)
    {
        Error = null;
        try { await work(lifetime.Token); }
        catch (HttpRequestException e) { Error = $"Workspace request failed ({e.StatusCode?.ToString() ?? "unreachable"}). Refresh to retry."; }
        catch (OperationCanceledException) when (!lifetime.IsCancellationRequested) { Error = "Request timed out. Please retry."; }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
    }

    public void Dispose()
    {
        lifetime.Cancel();
        lifetime.Dispose();
        GC.SuppressFinalize(this);
    }
}
