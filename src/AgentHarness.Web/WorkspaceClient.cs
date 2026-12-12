using AgentHarness.Runtime;

namespace AgentHarness.Web;

public sealed class WorkspaceClient(HttpClient http)
{
    public async Task<T> ReadAsync<T>(string resource, CancellationToken token) =>
        await http.GetFromJsonAsync<T>("/api/v1/agent/" + resource, token) ?? throw new InvalidDataException();

    public async Task<RunEntry> RunAsync(AgentRequest request, CancellationToken token)
    {
        using var response = await http.PostAsJsonAsync("/api/v1/agent/runs", request, token);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<RunEntry>(token) ?? throw new InvalidDataException();
    }
}
