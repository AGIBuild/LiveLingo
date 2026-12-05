using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace LiveLingo.Core.Cloud;

/// <summary>One model the provider lists. Prices are in the region's own currency (CNY for cn-beijing); the list does not say.</summary>
public sealed record ProviderModel(
    string Id,
    IReadOnlyList<string> Capabilities,
    DateTime? Published,
    decimal? InputPrice,
    decimal? OutputPrice,
    decimal? PricePerSecond,
    int? ContextWindow);

public enum CloudProbeStatus
{
    Ok,

    /// <summary>The provider refused the key. A key belongs to one region, so a wrong region looks the same.</summary>
    Unauthorized,

    Unreachable,

    /// <summary>The provider answered, but not with a model list.</summary>
    Failed
}

public sealed record CloudProbeResult(CloudProbeStatus Status, IReadOnlyList<ProviderModel> Models, int Total)
{
    public static CloudProbeResult Of(CloudProbeStatus status) => new(status, [], 0);
}

/// <summary>Checks a key against a provider and reads the models it offers. No user text or audio is involved.</summary>
public interface ICloudModelProbe
{
    /// <exception cref="ArgumentException"><paramref name="baseUrl"/> is not a Bailian host: the key is only ever sent to those.</exception>
    Task<CloudProbeResult> ProbeAsync(string baseUrl, string apiKey, CancellationToken ct);
}

/// <summary>
/// Reads <c>GET /api/v1/models</c> of the region the base URL points at. The list is not authoritative: it omits models
/// that work (<c>qwen-audio-3.1-asr-flash-message</c>) and includes ones the app cannot use, so it only enriches.
/// </summary>
public sealed class BailianModelProbe(HttpClient http) : ICloudModelProbe
{
    private const int PageSize = 20;

    // 400 models at most; the catalog has ~120.
    private const int MaxPages = 20;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    public async Task<CloudProbeResult> ProbeAsync(string baseUrl, string apiKey, CancellationToken ct)
    {
        var region = BailianRegions.Of(baseUrl) ?? throw new ArgumentException("Not a Bailian address.", nameof(baseUrl));
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(Timeout);
        try
        {
            var first = await GetPageAsync(region, apiKey.Trim(), 1, limit.Token).ConfigureAwait(false);
            if (first.Status != CloudProbeStatus.Ok)
                return CloudProbeResult.Of(first.Status);

            var pages = Math.Min(MaxPages, (first.Total + PageSize - 1) / PageSize);
            var rest = await Task.WhenAll(Enumerable.Range(2, Math.Max(0, pages - 1))
                .Select(page => GetPageAsync(region, apiKey.Trim(), page, limit.Token))).ConfigureAwait(false);
            if (rest.Any(page => page.Status != CloudProbeStatus.Ok))
                return CloudProbeResult.Of(CloudProbeStatus.Failed);

            return new CloudProbeResult(CloudProbeStatus.Ok, [.. first.Models.Concat(rest.SelectMany(page => page.Models))], first.Total);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && !ct.IsCancellationRequested)
        {
            return CloudProbeResult.Of(CloudProbeStatus.Unreachable);
        }
    }

    private async Task<(CloudProbeStatus Status, IReadOnlyList<ProviderModel> Models, int Total)> GetPageAsync(
        BailianRegion region, string apiKey, int page, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, region.ModelsUri(page, PageSize));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        using var response = await http.SendAsync(request, ct).ConfigureAwait(false);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return (CloudProbeStatus.Unauthorized, [], 0);
        if (!response.IsSuccessStatusCode)
            return (CloudProbeStatus.Failed, [], 0);

        try
        {
            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false), cancellationToken: ct).ConfigureAwait(false);
            var output = doc.RootElement.GetProperty("output");
            var models = output.GetProperty("models").EnumerateArray().Select(Parse).ToArray();
            return (CloudProbeStatus.Ok, models, output.GetProperty("total").GetInt32());
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return (CloudProbeStatus.Failed, [], 0);
        }
    }

    private static ProviderModel Parse(JsonElement model)
    {
        var prices = model.TryGetProperty("prices", out var tiers) && tiers.ValueKind == JsonValueKind.Array && tiers.GetArrayLength() > 0
            && tiers[0].TryGetProperty("prices", out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray().ToArray()
            : [];

        decimal? Price(string type) => prices
            .Where(price => price.GetProperty("type").GetString() == type)
            .Select(price => decimal.TryParse(price.GetProperty("price").GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : (decimal?)null)
            .FirstOrDefault();

        int? context = model.TryGetProperty("model_info", out var info) && info.ValueKind == JsonValueKind.Object
            && info.TryGetProperty("context_window", out var window) && window.ValueKind == JsonValueKind.Number
            ? window.GetInt32()
            : null;
        DateTime? published = model.TryGetProperty("published_time", out var time)
            && DateTime.TryParse(time.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
        var capabilities = model.TryGetProperty("capabilities", out var caps) && caps.ValueKind == JsonValueKind.Array
            ? caps.EnumerateArray().Select(cap => cap.GetString() ?? "").ToArray()
            : [];

        return new ProviderModel(
            model.GetProperty("model").GetString() ?? "",
            capabilities,
            published,
            Price("input_token"),
            Price("output_token"),
            Price("content_duration"),
            context);
    }
}
