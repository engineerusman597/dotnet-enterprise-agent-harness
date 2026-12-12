namespace AgentHarness.Application;

public sealed record SystemInfo(string Name, string Milestone, string ApiVersion)
{
    public static SystemInfo Current { get; } = new("Enterprise AI Agent Harness", "M6", "v1");
}
