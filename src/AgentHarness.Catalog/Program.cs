using System.Text.Json;
using AgentHarness.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder();
string Setting(string name) => builder.Configuration[name] ?? throw new InvalidOperationException($"Configure {name}.");
var repository = new CatalogRepository(Setting("Catalog:Source"), Setting("Catalog:Store"));
var mode = args.FirstOrDefault() ?? "watch";
if (mode == "watch")
{
    builder.Services.AddSingleton(repository);
    builder.Services.AddHostedService<CatalogWorker>();
    await builder.Build().RunAsync();
    return;
}

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45));
var token = deadline.Token;
object? result = mode switch
{
    "sync" => (await repository.SyncAsync(token)).Version,
    "show" => await repository.ReadAsync(args.Length > 1 ? int.Parse(args[1]) : null, token),
    "review" when args.Length == 7 => await repository.ApproveAsync(int.Parse(args[1]), args[2], args[3],
        args[4].Split(',', StringSplitOptions.RemoveEmptyEntries), args[5].Length == 0 ? null : args[5], args[6], token),
    _ => throw new ArgumentException("Use watch, sync, show [version], or review version entity description synonyms metric reviewer.")
};
Console.WriteLine(JsonSerializer.Serialize(result));

internal sealed class CatalogWorker(CatalogRepository catalog, ILogger<CatalogWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        int? last = null;
        do
        {
            try
            {
                var version = await catalog.SyncAsync(stoppingToken);
                if (last != version.Version) logger.LogInformation("Catalog version {Version} includes {Count} entities.", version.Version, version.Entities.Length);
                last = version.Version;
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Catalog synchronization failed ({ErrorType}). Retrying on next interval.", error.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
