using AgentHarness.Api;
using AgentHarness.Runtime;
using Amazon;
using Amazon.BedrockRuntime;
using Amazon.BedrockRuntime.Model;
using Amazon.Runtime;
using Amazon.Runtime.Documents;
using System.Text.Json;

namespace AgentHarness.UnitTests;

public sealed class BedrockTests
{
    private sealed class RecordedClient() : AmazonBedrockRuntimeClient(new AnonymousAWSCredentials(), RegionEndpoint.USEast1)
    {
        public override Task<ConverseResponse> ConverseAsync(ConverseRequest request, CancellationToken token = default)
        {
            Assert.Equal("fixture-model", request.ModelId);
            Assert.Equal("report", Assert.Single(request.ToolConfig.Tools).ToolSpec.Name);
            Assert.InRange(request.InferenceConfig.MaxTokens!.Value, 1, 100);
            var content = request.Messages.Count == 1
                ? new ContentBlock { ToolUse = new ToolUseBlock { ToolUseId = "c1", Name = "report", Input = Document.FromObject(new Dictionary<string, object>()) } }
                : new ContentBlock { Text = "Verified fixture." };
            if (request.Messages.Count > 1) Assert.Equal("c1", request.Messages.Last().Content.Single().ToolResult.ToolUseId);
            return Task.FromResult(new ConverseResponse
            {
                Output = new ConverseOutput { Message = new Message { Role = ConversationRole.Assistant, Content = [content] } },
                Usage = new TokenUsage { InputTokens = 5, OutputTokens = 3, TotalTokens = 8 },
                StopReason = content.ToolUse == null ? StopReason.End_turn : StopReason.Tool_use
            });
        }
    }

    [Fact]
    public async Task ConverseAdapterTranslatesToolRoundTripAndUsage()
    {
        using var aws = new RecordedClient();
        using var client = aws.AsIChatClient("fixture-model");
        var adapter = new BedrockModel(client);
        ToolSpec[] tools = [new("report", "Read test data", JsonSerializer.SerializeToElement(new { type = "object", properties = new { } }))];
        var token = TestContext.Current.CancellationToken;
        var first = await adapter.NextAsync("report", tools, [], 100, token);
        Assert.Equal("report", first.Call!.Name);
        var second = await adapter.NextAsync("report", tools, [new(first.Call, JsonSerializer.SerializeToElement(new { count = 2 }))], 100, token);
        Assert.Equal("Verified fixture.", second.Answer);
        Assert.Equal(8, second.Tokens);
    }
}
