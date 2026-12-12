using System.ComponentModel;
using AgentHarness.Application;
using AgentHarness.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
var server = builder.Services.AddMcpServer().WithStdioServerTransport().WithTools<HostTools>();
if (builder.Configuration["Tools:Source"] is string source && builder.Configuration["Tools:Store"] is string store)
{
    builder.Services.AddSingleton(new ReportingTools(source, store));
    server.WithTools<CommerceTools>();
}
await builder.Build().RunAsync();

[McpServerToolType]
internal sealed class HostTools
{
    [McpServerTool(Name = "host_info", ReadOnly = true)]
    [Description("Identify this local MCP host and the installed milestone.")]
    public static string GetHostInfo() => $"{SystemInfo.Current.Name} / {SystemInfo.Current.Milestone}";
}
