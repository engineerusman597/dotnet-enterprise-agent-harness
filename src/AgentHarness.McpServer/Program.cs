using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Services.AddMcpServer().WithStdioServerTransport().WithTools<HostTools>();
await builder.Build().RunAsync();

[McpServerToolType]
internal sealed class HostTools
{
    [McpServerTool(Name = "host_info", ReadOnly = true)]
    [Description("Identify this local MCP host and the installed milestone.")]
    public static string GetHostInfo() => "Enterprise AI Agent Harness / M1";
}
