using System.Net;
using System.Text;
using LiveLingo.Core.Cloud;
using LiveLingo.Core.Inference;
using NSubstitute;

namespace LiveLingo.Core.Tests.Cloud;

public class RoutedChatClientTests
{
    private sealed class StubHandler : HttpMessageHandler
    {
        public List<(Uri Uri, string? Auth, string Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add((request.RequestUri!, request.Headers.Authorization?.ToString(), await request.Content!.ReadAsStringAsync(ct)));
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    "data: {\"choices\":[{\"delta\":{\"content\":\"cloud text\"}}]}\n\n" +
                    "data: {\"choices\":[{\"delta\":{},\"finish_reason\":\"stop\"}]}\n\ndata: [DONE]\n\n",
                    Encoding.UTF8, "text/event-stream")
            };
        }
    }

    private static readonly IReadOnlyDictionary<string, object> Extra = new Dictionary<string, object> { ["top_k"] = 20 };

    private static (RoutedChatClient Client, IChatCompletionClient Local, StubHandler Handler, ICloudRoutes Routes) Create(CloudRoute? route)
    {
        var local = Substitute.For<IChatCompletionClient>();
        local.CompleteAsync(Arg.Any<ChatRequest>(), Arg.Any<CancellationToken>())
            .Returns(new ChatCompletion("local text", 1, 2, 3));
        var routes = Substitute.For<ICloudRoutes>();
        routes.GetAsync(InferenceRole.Translator, Arg.Any<CancellationToken>()).Returns(route);
        var handler = new StubHandler();
        return (new RoutedChatClient(InferenceRole.Translator, routes, local, new HttpClient(handler)), local, handler, routes);
    }

    [Fact]
    public async Task WithoutACloudRoute_TheLocalServerIsUsed_AndNothingLeavesTheMachine()
    {
        var (client, local, handler, _) = Create(route: null);

        var result = await client.CompleteAsync(new ChatRequest("p", 8, 0, Extra), CancellationToken.None);

        Assert.Equal("local text", result.Text);
        await local.Received(1).CompleteAsync(Arg.Any<ChatRequest>(), Arg.Any<CancellationToken>());
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task WithACloudRoute_TheRequestGoesToTheEndpoint_WithKeyAndModel_AndNotToTheLocalServer()
    {
        var route = CloudRoute.Create("https://example.openai.azure.com/openai/v1", "gpt-4.1-mini", "sk-test");
        var (client, local, handler, _) = Create(route);

        var result = await client.CompleteAsync(new ChatRequest("翻译这个", 8, 0, Extra), CancellationToken.None);

        Assert.Equal("cloud text", result.Text);
        await local.DidNotReceiveWithAnyArgs().CompleteAsync(default!, default);
        var (uri, auth, body) = Assert.Single(handler.Requests);
        Assert.Equal("https://example.openai.azure.com/openai/v1/chat/completions", uri.ToString());
        Assert.Equal("Bearer sk-test", auth);
        Assert.Contains("\"model\":\"gpt-4.1-mini\"", body);
        Assert.DoesNotContain("top_k", body);
    }

    [Theory]
    [InlineData("https://dashscope.aliyuncs.com/compatible-mode/v1", "qwen3.8-flash", true)]
    [InlineData("https://ws-1.cn-beijing.maas.aliyuncs.com/compatible-mode/v1", "qwen4-max", true)]
    [InlineData("https://dashscope.aliyuncs.com/compatible-mode/v1", "qwen3-235b-a22b-thinking-2507", false)]
    [InlineData("https://example.openai.azure.com/openai/v1", "qwen3.8-flash", false)]
    [InlineData("https://api.openai.com/v1", "gpt-4.1-mini", false)]
    public async Task OnlyBailianIsToldNotToThink_AndNeverAModelThatOnlyThinks(string baseUrl, string model, bool expected)
    {
        var (client, _, handler, _) = Create(CloudRoute.Create(baseUrl, model, "sk-test"));

        await client.CompleteAsync(new ChatRequest("p", 8, 0, Extra), CancellationToken.None);

        Assert.Equal(expected, Assert.Single(handler.Requests).Body.Contains("\"enable_thinking\":false", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheThinkingTheServerReports_IsKept_ToExplainASlowAnswer()
    {
        var handler = new HttpClientHandlerStub(
            "data: {\"choices\":[{\"delta\":{\"content\":\"hi\"}}]}\n\n" +
            "data: {\"choices\":[{\"delta\":{},\"finish_reason\":\"stop\"}]}\n\n" +
            "data: {\"choices\":[],\"usage\":{\"completion_tokens\":900,\"completion_tokens_details\":{\"reasoning_tokens\":880}}}\n\ndata: [DONE]\n\n");
        var client = new OpenAiChatClient(new HttpClient(handler), new Uri("https://x.example/v1/chat/completions"), "m", "k");

        var result = await client.CompleteAsync(new ChatRequest("p", 8, 0, Extra), CancellationToken.None);

        Assert.Equal((900, 880), (result.OutputTokens, result.ReasoningTokens));
    }

    private sealed class HttpClientHandlerStub(string sse) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(sse, Encoding.UTF8, "text/event-stream") });
    }

    [Fact]
    public async Task TheRouteIsReadOnEveryCall_SoSettingsChangesApplyImmediately()
    {
        var route = CloudRoute.Create("https://api.example.com/v1", "m", "k");
        var (client, local, handler, routes) = Create(null);
        await client.CompleteAsync(new ChatRequest("p", 8, 0, Extra), CancellationToken.None);

        routes.GetAsync(InferenceRole.Translator, Arg.Any<CancellationToken>()).Returns(route);
        await client.CompleteAsync(new ChatRequest("p", 8, 0, Extra), CancellationToken.None);

        await local.Received(1).CompleteAsync(Arg.Any<ChatRequest>(), Arg.Any<CancellationToken>());
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task ACloudAlias_IsNotPresentedAsAProviderConfirmedModel()
    {
        var usage = new ModelUsage();
        var uses = new List<ModelUse>();
        usage.Changed += uses.Add;
        var routes = Substitute.For<ICloudRoutes>();
        routes.GetAsync(InferenceRole.Translator, Arg.Any<CancellationToken>())
            .Returns(CloudRoute.Create("https://example.com/v1", "deployment", "key"));
        var client = new RoutedChatClient(InferenceRole.Translator, routes,
            Substitute.For<IChatCompletionClient>(), new HttpClient(new StubHandler()), usage);
        await client.CompleteAsync(new ChatRequest("p", 8, 0, Extra), CancellationToken.None);
        var use = Assert.Single(uses);
        Assert.True(use.Cloud);
        Assert.False(use.Confirmed);
        Assert.Equal("deployment", use.Name);
    }

    [Fact]
    public async Task ACloudUse_NamesTheEndpointThatServedIt()
    {
        var usage = new ModelUsage();
        var uses = new List<ModelUse>();
        usage.Changed += uses.Add;
        var routes = Substitute.For<ICloudRoutes>();
        routes.GetAsync(InferenceRole.Translator, Arg.Any<CancellationToken>())
            .Returns(CloudRoute.Create("https://example.com/v1", "deployment", "key", " Foundry · 东亚 "));
        var client = new RoutedChatClient(InferenceRole.Translator, routes,
            Substitute.For<IChatCompletionClient>(), new HttpClient(new StubHandler()), usage);

        await client.CompleteAsync(new ChatRequest("p", 8, 0, Extra), CancellationToken.None);

        Assert.All(uses, use => Assert.Equal("Foundry · 东亚", use.Endpoint));
        Assert.Equal("deployment", Assert.Single(uses).Label);
    }

    [Fact]
    public async Task ACloudFailure_IsReported_NotSilentlyRetriedLocally()
    {
        var route = CloudRoute.Create("https://api.example.com/v1", "m", "k");
        var local = Substitute.For<IChatCompletionClient>();
        var routes = Substitute.For<ICloudRoutes>();
        routes.GetAsync(InferenceRole.Translator, Arg.Any<CancellationToken>()).Returns(route);
        var failing = new HttpClient(new FailingHandler());
        var client = new RoutedChatClient(InferenceRole.Translator, routes, local, failing);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.CompleteAsync(new ChatRequest("p", 8, 0, Extra), CancellationToken.None));

        await local.DidNotReceiveWithAnyArgs().CompleteAsync(default!, default);
    }

    private sealed class FailingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
    }

    [Fact]
    public async Task WarmPromptAsync_WarmsLocalOnly_AndSkipsWhenCloudRouteIsActive()
    {
        var (localClient, local, handler, routes) = Create(route: null);
        await localClient.WarmPromptAsync("system", Extra, CancellationToken.None);
        await local.Received(1).WarmPromptAsync("system", Extra, CancellationToken.None);
        Assert.Empty(handler.Requests);

        routes.GetAsync(InferenceRole.Translator, Arg.Any<CancellationToken>())
            .Returns(CloudRoute.Create("https://api.example.com/v1", "m", "k"));
        await localClient.WarmPromptAsync("system-2", Extra, CancellationToken.None);
        await local.Received(1).WarmPromptAsync(
            Arg.Any<string>(),
            Arg.Any<IReadOnlyDictionary<string, object>>(),
            Arg.Any<CancellationToken>(),
            Arg.Any<string>());
        Assert.Empty(handler.Requests);
    }
}
