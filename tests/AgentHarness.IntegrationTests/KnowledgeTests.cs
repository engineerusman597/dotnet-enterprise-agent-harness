using AgentHarness.Infrastructure;
using DotNet.Testcontainers.Builders;

namespace AgentHarness.IntegrationTests;

[Trait("Category", "Docker")]
public sealed class KnowledgeTests
{
    [Fact]
    public async Task VectorStorePublishesOnlyCurrentTenantChunks()
    {
        const string image = "qdrant/qdrant:v1.20.3@sha256:688a2aad51c5d5321b475f797ba54d706c712988b80a20d4a56bc70b321f3649";
        var token = TestContext.Current.CancellationToken;
        await using var container = new ContainerBuilder(image).WithPortBinding(6333, true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(6333).ForPath("/readyz"))).Build();
        await container.StartAsync(token);
        using var http = new HttpClient { BaseAddress = new Uri($"http://{container.Hostname}:{container.GetMappedPublicPort(6333)}/") };
        var index = new KnowledgeIndex(http, new HashEmbedding());
        KnowledgeDocument[] original = [new("manual", "Northline returns policy RIDGE-30"), new("stock", "Inventory replenishment")];
        Assert.Equal(2, (await index.IndexAsync(1, original, token)).Updated);
        Assert.Equal(0, (await index.IndexAsync(1, original, token)).Updated);
        await index.IndexAsync(2, [new("manual", "Paperfield returns policy MILL-14")], token);
        var first = await index.SearchAsync(1, "returns policy", 5, token);
        Assert.Contains(first, hit => hit.Source == "manual" && hit.Text.Contains("RIDGE-30"));
        Assert.DoesNotContain(first, hit => hit.Text.Contains("MILL-14"));
        Assert.Equal(1, (await index.IndexAsync(1, [new("manual", "Northline returns policy RIDGE-45")], token)).Updated);
        var after = await index.SearchAsync(1, "returns policy", 5, token);
        Assert.Contains(after, hit => hit.Text.Contains("RIDGE-45"));
        Assert.DoesNotContain(after, hit => hit.Text.Contains("RIDGE-30") || hit.Source == "stock");
        await index.IndexAsync(1, [], token);
        Assert.Empty(await index.SearchAsync(1, "returns policy", 3, token));
    }
}
