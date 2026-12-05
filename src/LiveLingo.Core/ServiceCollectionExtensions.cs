using LiveLingo.Core.Cleanup;
using LiveLingo.Core.Cloud;
using LiveLingo.Core.Dictation;
using LiveLingo.Core.Inference;
using LiveLingo.Core.LocalHost;
using LiveLingo.Core.LocalHost.Providers;
using LiveLingo.Core.Models;
using LiveLingo.Core.Speech;
using LiveLingo.Core.Speech.Cloud;
using LiveLingo.Core.Speech.Native;
using LiveLingo.Core.Transcription;
using LiveLingo.Core.Translation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Timeout;

namespace LiveLingo.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLiveLingoCore(
        this IServiceCollection services,
        Action<CoreOptions>? configure = null)
    {
        var coreOptions = new CoreOptions();
        configure?.Invoke(coreOptions);
        services.AddSingleton(coreOptions);
        services.AddSingleton<IOptions<CoreOptions>>(_ => Options.Create(coreOptions));

        services.AddHttpClient<ModelManager>()
            .AddResilienceHandler("model-download", pipeline =>
            {
                pipeline.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = 3,
                    BackoffType = DelayBackoffType.Exponential,
                    Delay = TimeSpan.FromSeconds(2),
                    ShouldHandle = args => ValueTask.FromResult(
                        args.Outcome.Exception is HttpRequestException or IOException ||
                        args.Outcome.Result is
                        {
                            IsSuccessStatusCode: false, StatusCode: System.Net.HttpStatusCode.RequestTimeout
                            or System.Net.HttpStatusCode.BadGateway
                            or System.Net.HttpStatusCode.ServiceUnavailable
                            or System.Net.HttpStatusCode.GatewayTimeout
                        })
                });
                pipeline.AddTimeout(TimeSpan.FromMinutes(3));
            });
        services.AddSingleton<IModelManager>(sp => sp.GetRequiredService<ModelManager>());
        services.AddSingleton<IModelDownloadCoordinator, InProcessModelDownloadCoordinator>();
        services.AddSingleton<IHardwareProbe, SystemHardwareProbe>();

        services.AddSingleton<IProcessInspector, SystemProcessInspector>();
        services.AddSingleton(sp => new ServerPidRegistry(
            sp.GetRequiredService<CoreOptions>().RuntimeStatePath,
            sp.GetRequiredService<IProcessInspector>(),
            sp.GetRequiredService<ILogger<ServerPidRegistry>>()));
        services.AddSingleton<ILlamaProcessLauncher, LlamaProcessLauncher>();
        services.AddSingleton<IServerHealthProbe, HttpHealthProbe>();
        services.AddSingleton<IPortAllocator, LoopbackPortAllocator>();
        services.AddSingleton(LlamaServerHostOptions.Default);
        services.AddSingleton(sp => new LlamaServerHost(
            sp.GetRequiredService<IModelManager>(),
            ModelCatalog.LlamaRuntime,
            sp.GetRequiredService<ILlamaProcessLauncher>(),
            sp.GetRequiredService<IServerHealthProbe>(),
            sp.GetRequiredService<IPortAllocator>(),
            sp.GetRequiredService<CoreOptions>(),
            sp.GetRequiredService<LlamaServerHostOptions>(),
            TimeProvider.System,
            sp.GetRequiredService<ILogger<LlamaServerHost>>(),
            sp.GetRequiredService<IHardwareProbe>().Detect()));
        services.AddSingleton<IQwenWebSocketTransport>(ClientWebSocketTransport.Shared);
        services.AddSingleton<SherpaSpeechEngine>();
        services.AddSingleton<RoutedSpeechEngine>(sp => new RoutedSpeechEngine(
            sp.GetRequiredService<ICloudRoutes>(),
            sp.GetRequiredService<SherpaSpeechEngine>(),
            sp.GetRequiredService<IQwenWebSocketTransport>(),
            CloudHttp,
            sp.GetRequiredService<ILogger<RoutedSpeechEngine>>(),
            sp.GetRequiredService<ModelUsage>(),
            sp.GetRequiredService<ILocalHostRoutes>()));
        services.AddSingleton<IDictationSessionFactory>(sp => sp.GetRequiredService<RoutedSpeechEngine>());
        services.AddSingleton<ISpeechWarmup>(sp => sp.GetRequiredService<RoutedSpeechEngine>());
        services.AddSingleton<IAudioFileTranscriber>(sp => sp.GetRequiredService<RoutedSpeechEngine>());

        // Everything stays on the machine unless the host registers routes (after this call) that send a role to the cloud.
        services.AddSingleton<ICloudRoutes, LocalOnlyRoutes>();
        services.AddSingleton<ICloudModelProbe>(_ => new BailianModelProbe(CloudHttp));
        services.AddSingleton<ILocalHostRoutes, NoLocalHostRoutes>();
        services.AddSingleton<ILocalHostProvider>(_ => new LmStudioFamilyProvider(LocalHostHttp));
        services.AddSingleton<ILocalHostProvider>(_ => new OllamaHostProvider(LocalHostHttp));
        services.AddSingleton<ILocalHostProvider>(_ => new GenericOpenAiLocalProvider(LocalHostHttp));
        services.AddSingleton(sp => new LocalHostRegistry(sp.GetServices<ILocalHostProvider>()));
        services.AddSingleton<ModelUsage>();
        services.AddSingleton<IInferenceWarmup>(sp => new LlamaWarmup(
            sp.GetRequiredService<LlamaServerHost>(),
            sp.GetRequiredService<ICloudRoutes>(),
            sp.GetRequiredService<CoreOptions>(),
            sp.GetRequiredService<ILocalHostRoutes>(),
            sp.GetRequiredService<LocalHostRegistry>()));
        // The cleanup of a passage and the polish of a whole dictation are one role: one client, so they are routed
        // (local, shared local host, or cloud) by the same setting.
        services.AddKeyedSingleton<IChatCompletionClient>(InferenceRole.Cleaner, (sp, _) => new RoutedChatClient(
            InferenceRole.Cleaner,
            sp.GetRequiredService<ICloudRoutes>(),
            new LocalChatClient(
                sp.GetRequiredService<LlamaServerHost>(),
                InferenceRole.Cleaner,
                () => InferenceModels.For(InferenceRole.Cleaner, sp.GetRequiredService<CoreOptions>().Models),
                sp.GetRequiredService<ModelUsage>()),
            CloudHttp,
            sp.GetRequiredService<ModelUsage>(),
            sp.GetRequiredService<ILocalHostRoutes>(),
            sp.GetRequiredService<LocalHostRegistry>(),
            sp.GetRequiredService<ILogger<RoutedChatClient>>()));
        services.AddSingleton<ITextCleaner>(sp =>
            new LlmTextCleaner(sp.GetRequiredKeyedService<IChatCompletionClient>(InferenceRole.Cleaner)));
        services.AddSingleton<IDictationPolisher>(sp =>
            new LlmDictationPolisher(sp.GetRequiredKeyedService<IChatCompletionClient>(InferenceRole.Cleaner)));
        services.AddSingleton<ITranslator>(sp => new LlmTranslator(new RoutedChatClient(
            InferenceRole.Translator,
            sp.GetRequiredService<ICloudRoutes>(),
            new LocalChatClient(
                sp.GetRequiredService<LlamaServerHost>(),
                InferenceRole.Translator,
                () => InferenceModels.For(InferenceRole.Translator, sp.GetRequiredService<CoreOptions>().Models),
                sp.GetRequiredService<ModelUsage>()),
            CloudHttp,
            sp.GetRequiredService<ModelUsage>(),
            sp.GetRequiredService<ILocalHostRoutes>(),
            sp.GetRequiredService<LocalHostRegistry>(),
            sp.GetRequiredService<ILogger<RoutedChatClient>>())));

        return services;
    }

    private static readonly HttpClient CloudHttp = new() { Timeout = TimeSpan.FromSeconds(120) };
    private static readonly HttpClient LocalHostHttp = new() { Timeout = TimeSpan.FromSeconds(120) };
}
