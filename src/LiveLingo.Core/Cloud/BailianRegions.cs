namespace LiveLingo.Core.Cloud;

/// <summary>One Alibaba Bailian (Model Studio) region. An API key belongs to exactly one region.</summary>
public sealed record BailianRegion(string Id, string Host, string ConsoleUrl, bool Domestic)
{
    /// <summary>The OpenAI-compatible base URL; the speech route derives its native endpoints from the same host.</summary>
    public string BaseUrl => $"https://{Host}/compatible-mode/v1";

    /// <summary>The native model-list endpoint (<c>GET</c>, Bearer key); not part of the OpenAI-compatible surface.</summary>
    public Uri ModelsUri(int page, int pageSize) => new($"https://{Host}/api/v1/models?page_no={page}&page_size={pageSize}");
}

public static class BailianRegions
{
    public static readonly IReadOnlyList<BailianRegion> All =
    [
        new("cn-beijing", "dashscope.aliyuncs.com", "https://bailian.console.aliyun.com/", true),
        new("singapore", "dashscope-intl.aliyuncs.com", "https://modelstudio.console.alibabacloud.com/", false),
        new("cn-hongkong", "cn-hongkong.dashscope.aliyuncs.com", "https://modelstudio.console.alibabacloud.com/", false),
        new("us-virginia", "dashscope-us.aliyuncs.com", "https://modelstudio.console.alibabacloud.com/", false)
    ];

    /// <summary>
    /// The region whose https host <paramref name="baseUrl"/> points at (any path), or null for every other service (wss included).
    /// A workspace's dedicated domain (<c>ws-xxx.cn-beijing.maas.aliyuncs.com</c>) is the same service as its region: the
    /// result keeps that host, so the key is checked, and requests go, to the address the user saved.
    /// </summary>
    public static BailianRegion? Of(string? baseUrl)
    {
        if (!Uri.TryCreate(baseUrl?.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            return null;

        var host = uri.Host.ToLowerInvariant();
        if (All.FirstOrDefault(region => region.Host == host) is { } known)
            return known;

        var labels = host.Split('.');
        return labels is [var workspace, var regionId, "maas", "aliyuncs", "com"] && workspace.Length > 0 && ById(regionId) is { } region
            ? region with { Host = host }
            : null;
    }

    public static BailianRegion? ById(string? id) => All.FirstOrDefault(region => region.Id == id);

    /// <summary>
    /// The base URL requests are built from. A Bailian endpoint saved with a native path (<c>/api/v1</c>, as speech used
    /// to ask for) must still reach <c>/compatible-mode/v1/chat/completions</c> when it serves a text stage.
    /// </summary>
    public static string RouteBaseUrl(string baseUrl) => Of(baseUrl)?.BaseUrl ?? baseUrl;
}
