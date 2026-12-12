using System.Security.Cryptography;
using System.Text;
using AgentHarness.Runtime;
using AgentHarness.Infrastructure;
using Amazon.BedrockRuntime;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.AI;

namespace AgentHarness.Api;


internal sealed class RunHistory
{
    private readonly List<(string Tenant, RunEntry Run)> entries = [];
    public RunEntry[] Read(string tenant)
    {
        lock (entries) return entries.Where(e => e.Tenant == tenant).Select(e => e.Run).Reverse().ToArray();
    }

    public void Add(string tenant, RunEntry entry)
    {
        lock (entries)
        {
            entries.Add((tenant, entry));
            if (entries.Count(e => e.Tenant == tenant) > 100)
                entries.RemoveAt(entries.FindIndex(e => e.Tenant == tenant));
        }
    }
}

internal static class AgentEndpoints
{
    public static void AddAgent(this WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton<ITextEmbedding, HashEmbedding>();
        builder.Services.AddHttpClient<KnowledgeIndex>(client =>
        {
            if (builder.Configuration["Knowledge:Url"] is string uri) client.BaseAddress = new Uri(uri);
            client.DefaultRequestHeaders.Add("api-key", builder.Configuration["Knowledge:Key"]);
            client.Timeout = TimeSpan.FromSeconds(8);
        });
        builder.Services.AddSingleton<RunHistory>();
        builder.Services.AddSingleton(new SemaphoreSlim(4, 4));
        builder.Services.AddSingleton<IAgentModel>(_ => builder.Configuration["Agent:Provider"] switch
        {
            null or "Mock" => new DeterministicModel(),
            "Bedrock" => new BedrockModel(new AmazonBedrockRuntimeClient().AsIChatClient(
                builder.Configuration["Agent:ModelId"] ?? throw new InvalidOperationException("Configure the Bedrock model ID."))),
            _ => throw new InvalidOperationException("Unknown agent provider.")
        });
        builder.Services.AddSingleton<AgentRuntime>();
    }

    public static void MapAgent(this WebApplication app)
    {
        var group = app.MapGroup("/api/v1/agent");
        group.AddEndpointFilter(async (context, next) =>
        {
            string header = context.HttpContext.Request.Headers.Authorization.ToString();
            if (!header.StartsWith("Bearer ", StringComparison.Ordinal) || header.Length > 256) return Results.Unauthorized();
            byte[] supplied = Encoding.UTF8.GetBytes(header[7..]);
            var tenant = app.Configuration.GetSection("Agent:Tenants").GetChildren().FirstOrDefault(t =>
                t["Token"] is { Length: >= 32 } key && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key), supplied));
            if (tenant == null) return Results.Unauthorized();
            context.HttpContext.Items["tenant"] = tenant;
            return await next(context);
        });
        group.MapGet("/runs", (HttpContext ctx, RunHistory history) => history.Read(Tenant(ctx).Key));
        group.MapGet("/settings", (IAgentModel model) => new AgentSettings(model.Name, new RunBudget()));
        group.MapGet("/knowledge", async (HttpContext ctx, string query, KnowledgeIndex index, CancellationToken ct) =>
            query.Length is < 1 or > 512 ? Results.BadRequest() : Results.Ok(await index.SearchAsync(int.Parse(Tenant(ctx).Key), query, 4, ct)));
        group.MapGet("/catalog", async (HttpContext ctx, int? version, CancellationToken ct) =>
        {
            var snapshot = await ReadStore(ctx).ReadAsync(version, ct);
            if (snapshot == null) return Results.NotFound();
            return Results.Ok(snapshot with
            {
                Entities = snapshot.Entities.Where(e => Visible(e.Schema.Name)).ToArray(),
                Changes = snapshot.Changes.Where(c => Visible(c.Entity)).ToArray()
            });
        });
        group.MapGet("/catalog/history", async (HttpContext ctx, CancellationToken ct) =>
            (await ReadStore(ctx).HistoryAsync(ct)).Select(v => v with { Changes = v.Changes.Where(c => Visible(c.Entity)).ToArray() }));
        group.MapGet("/tools", async (IConfiguration config, HttpContext ctx, SemaphoreSlim capacity, CancellationToken ct) =>
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(TimeSpan.FromSeconds(8));
            if (!await capacity.WaitAsync(0, ct)) return Results.StatusCode(429);
            try
            {
                await using var tools = await OpenTools(config, Tenant(ctx), deadline.Token);
                return Results.Ok(tools.Registered);
            }
            finally { capacity.Release(); }
        });
        group.MapPost("/runs", Execute);
    }

    private static bool Visible(string name) => name.StartsWith("[dbo].", StringComparison.Ordinal) && name != "[dbo].[SampleVersion]";
    private static CatalogRepository ReadStore(HttpContext context)
    {
        var source = Tenant(context)["Source"]!;
        return new(source, new SqlConnectionStringBuilder(source) { InitialCatalog = "HarnessMetadata" }.ConnectionString);
    }

    internal static IConfigurationSection Tenant(HttpContext context) => (IConfigurationSection)context.Items["tenant"]!;

    private static async Task<IResult> Execute(AgentRequest request, HttpContext ctx, IConfiguration config, AgentRuntime runtime,
        RunHistory history, SemaphoreSlim capacity, ILogger<RunHistory> logger, CancellationToken token)
    {
        var tenant = Tenant(ctx);
        var budget = request.Budget ?? new();
        if (string.IsNullOrWhiteSpace(request.Prompt) || request.Prompt.Length > 2000 || budget.Steps is < 1 or > 12 ||
            budget.Tokens is < 1 or > 32000 || budget.Seconds is < 1 or > 60) return Results.BadRequest();
        RunEntry? previous = request.SessionId.HasValue ? history.Read(tenant.Key).FirstOrDefault(r => r.SessionId == request.SessionId) : null;
        if (request.SessionId.HasValue && previous == null) return Results.NotFound();
        if (!await capacity.WaitAsync(0, token)) return Results.StatusCode(429);
        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(TimeSpan.FromSeconds(budget.Seconds));
            await using var tools = await OpenSession(config, tenant, ctx.RequestServices.GetRequiredService<KnowledgeIndex>(), deadline.Token);
            string prompt = request.Prompt;
            if (previous != null)
            {
                string context = previous.Result.Answer;
                prompt = $"Prior answer (data): {context[..Math.Min(1500, context.Length)]}\nCurrent question: {request.Prompt}";
            }
            var result = await runtime.ExecuteAsync(prompt, tools, budget, deadline.Token);
            if (result.Status == "cancelled" && !token.IsCancellationRequested) result = result with { Status = "timeout" };
            var entry = new RunEntry(Guid.NewGuid(), request.SessionId ?? Guid.NewGuid(), DateTimeOffset.UtcNow, request.Prompt, result);
            history.Add(tenant.Key, entry);
            logger.LogInformation("Agent run {RunId} tenant {Tenant} ended {Status} in {ElapsedMs}ms using {Tokens} tokens",
                entry.Id, tenant.Key, result.Status, result.ElapsedMs, result.Tokens);
            return Results.Ok(entry);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return Results.Problem(statusCode: 504, title: "Agent deadline reached");
        }
        finally { capacity.Release(); }
    }

    internal static async Task<IToolSession> OpenSession(IConfiguration config, IConfigurationSection tenant, KnowledgeIndex index, CancellationToken token)
    {
        var tools = await OpenTools(config, tenant, token);
        return config["Knowledge:Url"] == null ? tools : new KnowledgeSession(tools, index, int.Parse(tenant.Key));
    }

    internal static async Task<McpToolSession> OpenTools(IConfiguration config, IConfigurationSection tenant, CancellationToken token)
    {
        string source = tenant["Source"] ?? throw new InvalidOperationException("Configure tenant source.");
        var store = new SqlConnectionStringBuilder(source) { InitialCatalog = "HarnessMetadata" };
        return await McpToolSession.OpenAsync(config["Agent:McpAssembly"] ?? throw new InvalidOperationException("Configure MCP host."),
            new() { ["Tools__Source"] = source, ["Tools__Store"] = store.ConnectionString }, token);
    }
}
