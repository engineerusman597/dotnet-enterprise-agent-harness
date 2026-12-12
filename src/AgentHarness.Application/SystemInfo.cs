namespace AgentHarness.Application;

public sealed record SystemInfo(string Name, string Milestone, string ApiVersion)
{
    public static SystemInfo Current { get; } = new("Enterprise AI Agent Harness", "M2", "v1");
}
