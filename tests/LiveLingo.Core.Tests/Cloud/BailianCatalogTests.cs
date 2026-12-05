using System.Net;
using System.Text;
using LiveLingo.Core.Cloud;
using LiveLingo.Core.Inference;

namespace LiveLingo.Core.Tests.Cloud;

public class BailianCatalogTests
{
    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<(Uri Uri, string? Auth)> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            lock (Requests)
                Requests.Add((request.RequestUri!, request.Headers.Authorization?.ToString()));
            return Task.FromResult(respond(request));
        }
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static string Page(int total, params string[] models) =>
        $$$"""{"success":true,"output":{"total":{{{total}}},"models":[{{{string.Join(",", models)}}}]}}""";

    private static string Text(string id, string published, string input = "0.4", string output = "2.4", string caps = "\"TG\"") => $$$"""
        {"model":"{{{id}}}","capabilities":[{{{caps}}}],"published_time":"{{{published}}}",
         "prices":[{"range_name":"Default","prices":[{"type":"input_token","price":"{{{input}}}"},{"type":"output_token","price":"{{{output}}}"}]}],
         "model_info":{"context_window":1000000}}
        """;

    private static ProviderModel Model(string id, string published, params string[] caps) =>
        new(id, caps.Length == 0 ? ["TG"] : caps, DateTime.Parse(published, System.Globalization.CultureInfo.InvariantCulture), null, null, null, null);

    // The names and dates of the provider's list (user-captured, 2026-12).
    private static readonly ProviderModel[] Listed =
    [
        Model("qwen4-max", "2026-11-16"),
        Model("qwen4-35b-a3b", "2026-12-04"),
        Model("qwen3.8-max", "2026-08-02"),
        Model("qwen3.8-max-0902", "2026-09-02"),
        Model("qwen3.8-flash", "2026-08-20"),
        Model("qwen-audio-3.1-asr-flash", "2026-09-10", "ASR"),
        Model("qwen-audio-3.0-asr-flash", "2026-07-30", "ASR"),
        Model("qwen-audio-3.0-asr-flash-filetrans", "2026-07-30", "ASR"),
        Model("qwen-audio-3.0-asr-flash-streaming", "2026-07-30", "Realtime-ASR"),
        Model("fun-asr", "2026-04-01", "ASR"),
        Model("fun-asr-flash-2026-06-15", "2026-06-17", "ASR")
    ];

    // ---- probe -------------------------------------------------------------------------

    [Fact]
    public async Task Probe_ReadsEveryPage_SendsTheKeyOnlyAsABearerToTheRegionHost_AndParsesPricesContextAndDate()
    {
        var handler = new StubHandler(request => request.RequestUri!.Query.Contains("page_no=1", StringComparison.Ordinal)
            ? Json(Page(21, Text("qwen3.8-flash", "2026-08-20 10:00:00")))
            : Json(Page(21, Text("qwen4-max", "2026-11-16 10:00:00", "10", "30"))));
        var probe = new BailianModelProbe(new HttpClient(handler));

        var result = await probe.ProbeAsync("https://dashscope-intl.aliyuncs.com/compatible-mode/v1", " sk-test ", CancellationToken.None);

        Assert.Equal(CloudProbeStatus.Ok, result.Status);
        Assert.Equal(21, result.Total);
        Assert.Equal(["qwen3.8-flash", "qwen4-max"], result.Models.Select(m => m.Id).Order(StringComparer.Ordinal));
        Assert.All(handler.Requests, r =>
        {
            Assert.Equal("dashscope-intl.aliyuncs.com", r.Uri.Host);
            Assert.Equal("/api/v1/models", r.Uri.AbsolutePath);
            Assert.Equal("Bearer sk-test", r.Auth);
            Assert.DoesNotContain("sk-test", r.Uri.ToString(), StringComparison.Ordinal);
        });
        Assert.Equal(2, handler.Requests.Count);
        var flash = result.Models.Single(m => m.Id == "qwen3.8-flash");
        Assert.Equal((0.4m, 2.4m, 1_000_000), (flash.InputPrice, flash.OutputPrice, flash.ContextWindow));
        Assert.Equal(new DateTime(2026, 8, 20, 10, 0, 0), flash.Published);
    }

    [Fact]
    public async Task Probe_ReadsPerSecondPrices_AndToleratesMissingFields()
    {
        var asr = """{"model":"qwen-audio-3.0-asr-flash","capabilities":["ASR"],"prices":[{"prices":[{"type":"content_duration","price":"0.00022"}]}],"model_info":{"context_window":null}}""";
        var bare = """{"model":"x"}""";
        var probe = new BailianModelProbe(new HttpClient(new StubHandler(_ => Json(Page(2, asr, bare)))));

        var result = await probe.ProbeAsync("https://dashscope.aliyuncs.com/compatible-mode/v1", "sk", CancellationToken.None);

        Assert.Equal(0.00022m, result.Models[0].PricePerSecond);
        Assert.Null(result.Models[0].ContextWindow);
        Assert.Equal(("x", [], null), (result.Models[1].Id, result.Models[1].Capabilities, result.Models[1].InputPrice));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, CloudProbeStatus.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden, CloudProbeStatus.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError, CloudProbeStatus.Failed)]
    public async Task Probe_MapsRefusalsAndServerErrors(HttpStatusCode status, CloudProbeStatus expected)
    {
        var probe = new BailianModelProbe(new HttpClient(new StubHandler(_ => new HttpResponseMessage(status))));

        var result = await probe.ProbeAsync("https://dashscope.aliyuncs.com/compatible-mode/v1", "sk", CancellationToken.None);

        Assert.Equal(expected, result.Status);
        Assert.Empty(result.Models);
    }

    [Fact]
    public async Task Probe_AnUnexpectedBody_IsFailed_NotACrash()
    {
        var probe = new BailianModelProbe(new HttpClient(new StubHandler(_ => Json("""{"hello":"world"}"""))));

        var result = await probe.ProbeAsync("https://dashscope.aliyuncs.com/compatible-mode/v1", "sk", CancellationToken.None);

        Assert.Equal(CloudProbeStatus.Failed, result.Status);
    }

    [Fact]
    public async Task Probe_ANetworkFailure_IsUnreachable_ButCallerCancellationStillCancels()
    {
        var failing = new BailianModelProbe(new HttpClient(new StubHandler(_ => throw new HttpRequestException("down"))));
        Assert.Equal(CloudProbeStatus.Unreachable,
            (await failing.ProbeAsync("https://dashscope.aliyuncs.com/compatible-mode/v1", "sk", CancellationToken.None)).Status);

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var slow = new BailianModelProbe(new HttpClient(new StubHandler(_ => Json(Page(0)))));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => slow.ProbeAsync("https://dashscope.aliyuncs.com/compatible-mode/v1", "sk", cts.Token));
    }

    [Theory]
    [InlineData("https://api.openai.com/v1")]
    [InlineData("http://dashscope.aliyuncs.com/compatible-mode/v1")]
    [InlineData("https://dashscope.aliyuncs.com.evil.example/v1")]
    [InlineData("not a url")]
    public async Task Probe_NeverSendsTheKeyToAnythingButABailianHost(string baseUrl)
    {
        var handler = new StubHandler(_ => Json(Page(0)));
        var probe = new BailianModelProbe(new HttpClient(handler));

        await Assert.ThrowsAsync<ArgumentException>(() => probe.ProbeAsync(baseUrl, "sk", CancellationToken.None));

        Assert.Empty(handler.Requests);
    }

    // ---- regions -----------------------------------------------------------------------

    [Theory]
    [InlineData("https://dashscope.aliyuncs.com/api/v1", "cn-beijing")]
    [InlineData("https://dashscope.aliyuncs.com/compatible-mode/v1/", "cn-beijing")]
    [InlineData("https://DASHSCOPE-INTL.aliyuncs.com", "singapore")]
    [InlineData("https://cn-hongkong.dashscope.aliyuncs.com/api/v1", "cn-hongkong")]
    [InlineData("https://dashscope-us.aliyuncs.com/compatible-mode/v1", "us-virginia")]
    public void Regions_AreRecognizedByHost_WhateverThePath(string url, string id) =>
        Assert.Equal(id, BailianRegions.Of(url)?.Id);

    [Theory]
    [InlineData("https://ws-q50yvw46hgj8wy4k.cn-beijing.maas.aliyuncs.com/compatible-mode/v1", "cn-beijing")]
    [InlineData("https://WS-1.cn-hongkong.maas.aliyuncs.com", "cn-hongkong")]
    public void AWorkspaceDomain_IsItsRegion_ButKeepsItsOwnHost(string url, string id)
    {
        var region = BailianRegions.Of(url)!;

        Assert.Equal(id, region.Id);
        Assert.Equal(new Uri(url).Host, region.Host);
        Assert.Equal($"https://{new Uri(url).Host}/compatible-mode/v1", region.BaseUrl);
        Assert.Equal(BailianRegions.ById(id)!.ConsoleUrl, region.ConsoleUrl);
        Assert.Equal(region.BaseUrl, BailianRegions.RouteBaseUrl(url));
    }

    [Theory]
    [InlineData("https://cn-beijing.maas.aliyuncs.com/compatible-mode/v1")]
    [InlineData("https://ws-1.cn-beijing.maas.aliyuncs.com.evil.example/v1")]
    [InlineData("https://evil.example/ws-1.cn-beijing.maas.aliyuncs.com")]
    [InlineData("https://a.b.cn-beijing.maas.aliyuncs.com/v1")]
    [InlineData("https://ws-1.unknown-region.maas.aliyuncs.com/v1")]
    [InlineData("http://ws-1.cn-beijing.maas.aliyuncs.com/v1")]
    public void LookalikeAndUnknownWorkspaceDomains_AreNotBailian(string url) => Assert.Null(BailianRegions.Of(url));

    [Fact]
    public async Task Probe_OfAWorkspaceDomain_AsksThatHost()
    {
        var handler = new StubHandler(_ => Json(Page(0)));
        var probe = new BailianModelProbe(new HttpClient(handler));

        await probe.ProbeAsync("https://ws-1.cn-beijing.maas.aliyuncs.com/compatible-mode/v1", "sk", CancellationToken.None);

        Assert.Equal("ws-1.cn-beijing.maas.aliyuncs.com", Assert.Single(handler.Requests).Uri.Host);
    }

    [Theory]
    [InlineData("https://example.openai.azure.com/openai/v1")]
    [InlineData("wss://dashscope.aliyuncs.com/api-ws/v1/inference")]
    [InlineData("")]
    public void OtherServices_AreNotBailian(string url) => Assert.Null(BailianRegions.Of(url));

    [Fact]
    public void RouteBaseUrl_SendsABailianEndpointSavedWithTheNativePathToTheCompatibleOne_AndLeavesOthersAlone()
    {
        Assert.Equal("https://dashscope.aliyuncs.com/compatible-mode/v1", BailianRegions.RouteBaseUrl("https://dashscope.aliyuncs.com/api/v1"));
        Assert.Equal("https://x.example/v1", BailianRegions.RouteBaseUrl("https://x.example/v1"));
    }

    // ---- which speech models the app can speak to ----------------------------------------

    [Theory]
    [InlineData("qwen-audio-3.1-asr-flash-message", true)]
    [InlineData("qwen-audio-3.1-asr-flash", true)]
    [InlineData("qwen-audio-3.0-asr-flash", true)]
    [InlineData("qwen-audio-3.0-asr-flash-streaming", true)]
    [InlineData("fun-asr-realtime", true)]
    [InlineData("qwen3-asr-flash", true)]
    [InlineData("qwen-audio-3.0-asr-flash-filetrans", false)]
    [InlineData("qwen3-asr-flash-filetrans", false)]
    [InlineData("fun-asr", false)]
    [InlineData("fun-asr-flash-2026-06-15", false)]
    [InlineData("whisper-1", false)]
    [InlineData("", false)]
    public void SpeechModels_AreOnlyThoseWithAProtocol(string model, bool expected) =>
        Assert.Equal(expected, SpeechCloudRoute.IsBailianSpeechModel(model));

    // ---- recommendations -----------------------------------------------------------------

    [Fact]
    public void Cleaner_RecommendsTheLatestFlash_AndNothingElse()
    {
        var choices = CloudModelAdvisor.Choices(ModelStage.Cleaner, bailian: true, Listed, []);

        Assert.Equal(["qwen3.8-flash"], choices.Where(c => c.Recommended).Select(c => c.Id));
        Assert.Equal("qwen3.8-flash", choices[0].Id);
    }

    [Fact]
    public void Translator_RecommendsFlashAndTheLatestMax_NeverASnapshotOrAnOlderFlagship()
    {
        var choices = CloudModelAdvisor.Choices(ModelStage.Translator, bailian: true, Listed, []);

        Assert.Equal(["qwen3.8-flash", "qwen4-max"], choices.Where(c => c.Recommended).Select(c => c.Id));
        Assert.True(choices.Single(c => c.Id == "qwen3.8-max-0902").Snapshot);
        Assert.False(choices.Single(c => c.Id == "qwen3.8-max-0902").Recommended);
        Assert.False(choices.Single(c => c.Id == "qwen3.8-max").Recommended);
    }

    [Fact]
    public void TextStages_OfferOnlyTextGenerationModels_SnapshotsLast()
    {
        var choices = CloudModelAdvisor.Choices(ModelStage.Cleaner, bailian: true, Listed, []);

        Assert.DoesNotContain(choices, c => c.Id.Contains("asr", StringComparison.Ordinal));
        Assert.Equal("qwen3.8-max-0902", choices[^1].Id);
    }

    [Fact]
    public void Speech_PinsTheMessageModelEvenWhenTheListOmitsIt_AndOffersOnlyWhatTheAppCanSpeak()
    {
        var choices = CloudModelAdvisor.Choices(ModelStage.Speech, bailian: true, Listed, []);

        var message = choices[0];
        Assert.Equal((SpeechCloudRoute.QwenAudio31MessageModel, true, false), (message.Id, message.Recommended, message.Listed));
        Assert.Equal(
            ["qwen-audio-3.1-asr-flash", "qwen-audio-3.0-asr-flash", "qwen-audio-3.0-asr-flash-streaming"],
            choices.Skip(1).Select(c => c.Id));
        Assert.DoesNotContain(choices, c => c.Id.Contains("filetrans", StringComparison.Ordinal) || c.Id.StartsWith("fun-asr", StringComparison.Ordinal));
    }

    [Fact]
    public void BeforeTheCheck_SpeechStillHasItsPinnedModel_TextHasOnlyWhatWasTypedIn()
    {
        Assert.Equal([SpeechCloudRoute.QwenAudio31MessageModel], CloudModelAdvisor.Choices(ModelStage.Speech, true, null, []).Select(c => c.Id));

        var text = CloudModelAdvisor.Choices(ModelStage.Translator, true, null, ["my-model"]);
        var typed = Assert.Single(text);
        Assert.Equal(("my-model", true, false, false), (typed.Id, typed.Manual, typed.Listed, typed.Recommended));
    }

    [Fact]
    public void ANameTypedInThatTheListHasToo_IsNotListedTwice_AndASpeechNameThatIsThePinnedOneIsNotDuplicated()
    {
        var text = CloudModelAdvisor.Choices(ModelStage.Cleaner, true, Listed, ["qwen3.8-flash", "QWEN3.8-FLASH"]);
        Assert.Single(text, c => c.Id.Equals("qwen3.8-flash", StringComparison.OrdinalIgnoreCase));
        Assert.False(text.Single(c => c.Id == "qwen3.8-flash").Manual);

        var speech = CloudModelAdvisor.Choices(ModelStage.Speech, true, Listed, [SpeechCloudRoute.QwenAudio31MessageModel]);
        Assert.Single(speech, c => c.Id == SpeechCloudRoute.QwenAudio31MessageModel);
    }

    [Fact]
    public void ACustomService_OffersOnlyTheNamesTypedIn_WithNoRecommendation()
    {
        var choices = CloudModelAdvisor.Choices(ModelStage.Translator, bailian: false, Listed, ["gpt-4.1-mini"]);

        var only = Assert.Single(choices);
        Assert.Equal(("gpt-4.1-mini", false, true), (only.Id, only.Recommended, only.Manual));
    }

    [Fact]
    public void WithoutAFlashOrMax_NothingIsRecommended()
    {
        var choices = CloudModelAdvisor.Choices(ModelStage.Translator, true, [Model("qwen4-35b-a3b", "2026-12-04")], []);

        Assert.DoesNotContain(choices, c => c.Recommended);
    }
}
