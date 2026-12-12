using System.Net;

namespace AgentHarness.Web;

public enum ProbeState { Healthy, Unhealthy, Unknown }

public sealed record ProbeResult(string Label, string Path, ProbeState State, int? StatusCode);

public sealed class ApiStatusClient(HttpClient client)
{
    public Task<ProbeResult[]> CheckAsync(CancellationToken cancellationToken) => Task.WhenAll(
        ProbeAsync("API liveness", "/health/live", cancellationToken),
        ProbeAsync("Commerce readiness", "/health/ready", cancellationToken));

    private async Task<ProbeResult> ProbeAsync(string label, string path, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.GetAsync(path, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            var state = response.StatusCode switch
            {
                HttpStatusCode.OK => ProbeState.Healthy,
                HttpStatusCode.ServiceUnavailable => ProbeState.Unhealthy,
                _ => ProbeState.Unknown
            };
            return new(label, path, state, (int)response.StatusCode);
        }
        catch (HttpRequestException)
        {
            return new(label, path, ProbeState.Unknown, null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(label, path, ProbeState.Unknown, null);
        }
    }
}
