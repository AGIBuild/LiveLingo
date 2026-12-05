using LiveLingo.Core.Cloud;
using LiveLingo.Desktop.Services.Configuration;
using LiveLingo.Desktop.Settings;
using NSubstitute;

namespace LiveLingo.Desktop.Tests.Settings;

/// <summary>Checking a Bailian endpoint, the models it offers each stage, and the names typed in by hand.</summary>
public class SettingsCloudModelsTests
{
    private const string BailianUrl = "https://dashscope.aliyuncs.com/compatible-mode/v1";
    private const string Message = SpeechCloudRoute.QwenAudio31MessageModel;

    private static ProviderModel Text(string id, string published) =>
        new(id, ["TG"], DateTime.Parse(published, System.Globalization.CultureInfo.InvariantCulture), null, null, null, null);

    private static readonly CloudProbeResult Listed = new(
        CloudProbeStatus.Ok, [Text("qwen3.8-flash", "2026-08-20"), Text("qwen4-max", "2026-11-16")], 2);

    private static async Task<SettingsViewModelTests.Fixture> OpenAsync(
        Action<SettingsModel>? model = null, string? key = "sk-stored", CloudProbeResult? probe = null)
    {
        var settings = new SettingsModel();
        settings.Cloud.Endpoints =
        [
            new CloudEndpoint { Id = "bl", Name = "Bailian", BaseUrl = BailianUrl, SecretId = CloudTestData.SecretId("bl") },
            CloudTestData.Endpoint("custom", "Custom", CloudTestData.MainUrl, "m")
        ];
        model?.Invoke(settings);
        var f = new SettingsViewModelTests.Fixture(settings, key);
        f.Probe.ProbeAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(probe ?? Listed);
        await f.Vm.InitializeAsync();
        return f;
    }

    private static IEnumerable<string> Offered(SettingsViewModelTests.Fixture f, CloudStep step, string endpoint = "bl") =>
        f.Vm.CloudModels(step, f.Vm.Endpoints.Single(e => e.Id == endpoint)).Select(c => c.Id);

    [Fact]
    public async Task OpeningTheCloudList_ChecksOnlyBailianEndpointsWithAKey_WithTheStoredKey_OncePerSession()
    {
        var f = await OpenAsync();

        await f.Vm.CheckEndpointsAsync(null);
        await f.Vm.CheckEndpointsAsync(null);

        await f.Probe.Received(1).ProbeAsync(BailianUrl, "sk-stored", Arg.Any<CancellationToken>());
        await f.Probe.ReceivedWithAnyArgs(1).ProbeAsync(default!, default!, default);
        Assert.Equal(EndpointCheckState.Ok, f.Vm.EndpointChecks["bl"].State);
        Assert.False(f.Vm.EndpointChecks.ContainsKey("custom"));
    }

    [Fact]
    public async Task Recheck_ProbesAgain_AndAKeylessEndpointIsNeverProbed()
    {
        var f = await OpenAsync();
        await f.Vm.CheckEndpointsAsync(null);

        await f.Vm.CheckEndpointsAsync("bl");
        await f.Probe.ReceivedWithAnyArgs(2).ProbeAsync(default!, default!, default);

        var keyless = await OpenAsync(key: null);
        await keyless.Vm.CheckEndpointsAsync(null);
        await keyless.Probe.DidNotReceiveWithAnyArgs().ProbeAsync(default!, default!, default);
    }

    [Theory]
    [InlineData(CloudProbeStatus.Unauthorized, EndpointCheckState.Unauthorized)]
    [InlineData(CloudProbeStatus.Unreachable, EndpointCheckState.Unreachable)]
    [InlineData(CloudProbeStatus.Failed, EndpointCheckState.Failed)]
    public async Task ARefusedOrFailedCheck_IsShownAsSuch_WithNoModels(CloudProbeStatus status, EndpointCheckState expected)
    {
        var f = await OpenAsync(probe: new CloudProbeResult(status, [], 0));

        await f.Vm.CheckEndpointsAsync(null);

        Assert.Equal(expected, f.Vm.EndpointChecks["bl"].State);
        Assert.Empty(f.Vm.EndpointChecks["bl"].Models ?? []);
    }

    [Fact]
    public async Task TheListedModels_AreWhatTextStagesOffer_AndSpeechOffersItsPinnedModelBeforeAndAfterTheCheck()
    {
        var f = await OpenAsync();
        Assert.Empty(Offered(f, CloudStep.Translate));
        Assert.Equal([Message], Offered(f, CloudStep.Speech));

        await f.Vm.CheckEndpointsAsync(null);

        Assert.Equal(["qwen3.8-flash", "qwen4-max"], Offered(f, CloudStep.Translate));
        Assert.Equal(["qwen3.8-flash", "qwen4-max"], Offered(f, CloudStep.Clean));
        Assert.Equal([Message], Offered(f, CloudStep.Speech));
    }

    [Fact]
    public async Task APickedModel_NeedsConsentOnANewEndpoint_AndANameTheEndpointDoesNotOfferIsRefused()
    {
        var f = await OpenAsync();
        await f.Vm.CheckEndpointsAsync(null);

        f.Vm.SelectCloudModel(CloudStep.Translate, "bl", "not-offered");
        Assert.True(f.Vm.CloudInvalid);
        Assert.Null(f.Vm.PendingConsent);

        f.Vm.SelectCloudModel(CloudStep.Translate, "bl", "qwen4-max");
        Assert.Equal(new PendingCloudConsent(CloudStep.Translate, "bl", "qwen4-max", null), f.Vm.PendingConsent);
        Assert.Equal("", f.Vm.TranslatorModel);

        f.Vm.AnswerConsent(true);
        Assert.Equal(("bl", "qwen4-max"), (f.Last.Cloud.TranslatorEndpointId, f.Last.Cloud.TranslatorModel));
        Assert.Equal("qwen4-max", f.Vm.TranslatorModel);
    }

    [Fact]
    public async Task ChangingTheModelOfTheEndpointAStageAlreadyUses_AppliesAtOnce_WithoutAskingAgain()
    {
        var f = await OpenAsync(m =>
        {
            m.Cloud.TranslatorEndpointId = "bl";
            m.Cloud.TranslatorModel = "qwen3.8-flash";
        });
        await f.Vm.CheckEndpointsAsync(null);

        f.Vm.SelectCloudModel(CloudStep.Translate, "bl", "qwen4-max");

        Assert.Null(f.Vm.PendingConsent);
        Assert.Equal("qwen4-max", f.Last.Cloud.TranslatorModel);
    }

    [Fact]
    public async Task OneEndpoint_RunsADifferentModelPerStage()
    {
        var f = await OpenAsync();
        await f.Vm.CheckEndpointsAsync(null);

        f.Vm.TryApplyCloudModel(CloudStep.Clean, "bl", "qwen3.8-flash");
        f.Vm.TryApplyCloudModel(CloudStep.Translate, "bl", "qwen4-max");
        f.Vm.TryApplyCloudModel(CloudStep.Speech, "bl", Message);

        Assert.Equal(
            ("qwen3.8-flash", "qwen4-max", Message),
            (f.Last.Cloud.CleanerModel, f.Last.Cloud.TranslatorModel, f.Last.Cloud.SpeechModel));
    }

    [Fact]
    public async Task AddingAModelByHand_IsRefusedWhenEmpty_OrWhenSpeechCannotSpeakToIt_AndOtherwiseOfferedAtOnce()
    {
        var f = await OpenAsync();

        f.Vm.AddCloudModel(CloudStep.Translate, "bl", "  ");
        Assert.Equal(CloudModelError.Empty, f.Vm.ModelAddError);

        f.Vm.AddCloudModel(CloudStep.Speech, "bl", "qwen3-asr-flash-filetrans");
        Assert.Equal(CloudModelError.SpeechUnsupported, f.Vm.ModelAddError);
        Assert.Empty(f.Vm.Endpoints.Single(e => e.Id == "bl").ManualModels);

        f.Vm.AddCloudModel(CloudStep.Translate, "bl", " qwen-turbo ");
        Assert.Null(f.Vm.ModelAddError);
        Assert.Equal(["qwen-turbo"], f.Last.Cloud.Endpoints.Single(e => e.Id == "bl").ManualModels);
        Assert.Contains("qwen-turbo", Offered(f, CloudStep.Translate));
    }

    [Fact]
    public async Task AddingANameAlreadyOffered_ChangesNothing()
    {
        var f = await OpenAsync();
        await f.Vm.CheckEndpointsAsync(null);
        var saved = f.Saved.Count;

        f.Vm.AddCloudModel(CloudStep.Translate, "bl", "QWEN4-MAX");
        f.Vm.AddCloudModel(CloudStep.Speech, "bl", Message);

        Assert.Equal(saved, f.Saved.Count);
    }

    [Fact]
    public async Task ACustomEndpoint_TakesAnyTypedNameForSpeechToo_AsItsOwnTableDoesNotApply()
    {
        var f = await OpenAsync();

        f.Vm.AddCloudModel(CloudStep.Speech, "custom", "whisper-1");

        Assert.Null(f.Vm.ModelAddError);
        Assert.Contains("whisper-1", f.Last.Cloud.Endpoints.Single(e => e.Id == "custom").ManualModels);
    }

    [Fact]
    public async Task RemovingAHandTypedModel_SendsTheStagesThatRanOnItBackToLocal_AndLeavesOthersAlone()
    {
        var f = await OpenAsync(m =>
        {
            m.Cloud.Endpoints[0].ManualModels = ["qwen-turbo", "qwen-plus"];
            m.Cloud.TranslatorEndpointId = "bl";
            m.Cloud.TranslatorModel = "qwen-turbo";
            m.Cloud.CleanerEndpointId = "bl";
            m.Cloud.CleanerModel = "qwen-plus";
        });

        f.Vm.RemoveCloudModel("bl", "qwen-turbo");

        Assert.Equal(["qwen-plus"], f.Last.Cloud.Endpoints[0].ManualModels);
        Assert.Equal("", f.Last.Cloud.TranslatorEndpointId);
        Assert.Equal(("bl", "qwen-plus"), (f.Last.Cloud.CleanerEndpointId, f.Last.Cloud.CleanerModel));
    }

    // ---- the open form ----------------------------------------------------------------------

    [Fact]
    public async Task TheFormChecksTheKeyBeingTyped_AndAnEmptyKeyWhileEditingMeansTheStoredOne()
    {
        var f = await OpenAsync();
        f.Vm.OpenEndpointForm(null);

        await f.Vm.CheckFormAsync(BailianUrl + "/ ", " sk-typed ");
        await f.Probe.Received(1).ProbeAsync(BailianUrl + "/", "sk-typed", Arg.Any<CancellationToken>());
        Assert.Equal(EndpointCheckState.Ok, f.Vm.FormCheck.State);

        f.Vm.OpenEndpointForm("bl");
        Assert.Equal(EndpointCheckState.Unchecked, f.Vm.FormCheck.State);
        await f.Vm.CheckFormAsync(BailianUrl, "");
        await f.Probe.Received(1).ProbeAsync(BailianUrl, "sk-stored", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TheFormNeverSendsAKeyToAnAddressThatIsNotBailian_NorChecksWithoutOne()
    {
        var f = await OpenAsync();
        f.Vm.OpenEndpointForm(null);

        await f.Vm.CheckFormAsync("https://api.openai.com/v1", "sk-typed");
        await f.Vm.CheckFormAsync(BailianUrl, "");

        await f.Probe.DidNotReceiveWithAnyArgs().ProbeAsync(default!, default!, default);
        Assert.Equal(EndpointCheckState.Unchecked, f.Vm.FormCheck.State);
    }

    [Fact]
    public async Task SavingABailianEndpoint_NeedsNoModel_AndChecksItWithTheNewKey()
    {
        var f = await OpenAsync(key: null);
        f.Vm.OpenEndpointForm(null);
        f.Secrets.GetSecretAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns("sk-new");

        await f.Vm.SaveEndpointAsync("Bailian 2", BailianUrl, "", "sk-new");

        Assert.Null(f.Vm.Form);
        var saved = f.Last.Cloud.Endpoints.Single(e => e.Name == "Bailian 2");
        Assert.Empty(saved.ManualModels);
        await f.Probe.Received(1).ProbeAsync(BailianUrl, "sk-new", Arg.Any<CancellationToken>());
        Assert.Equal(EndpointCheckState.Ok, f.Vm.EndpointChecks[saved.Id].State);
    }

    [Fact]
    public async Task ACustomEndpoint_StillNeedsAModelName()
    {
        var f = await OpenAsync();
        f.Vm.OpenEndpointForm(null);

        await f.Vm.SaveEndpointAsync("Contoso", "https://api.contoso.example/v1", "", "sk");

        Assert.NotNull(f.Vm.Form?.Error);
    }

    [Fact]
    public async Task DeletingAnEndpoint_ForgetsItsCheck()
    {
        var f = await OpenAsync();
        await f.Vm.CheckEndpointsAsync(null);

        f.Vm.DeleteEndpoint("bl");
        await f.Vm.AnswerDeleteEndpointAsync(true);

        Assert.False(f.Vm.EndpointChecks.ContainsKey("bl"));
    }
}
