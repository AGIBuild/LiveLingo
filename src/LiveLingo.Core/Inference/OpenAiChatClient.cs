using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace LiveLingo.Core.Inference;

/// <param name="endpoint">The full chat-completions URL (for example <c>http://127.0.0.1:8080/v1/chat/completions</c>).</param>
/// <param name="model">Model or deployment name; local llama-server serves one model and needs none.</param>
/// <param name="bearerToken">API key sent as a bearer token; null for the local server.</param>
/// <param name="sendProviderExtras">
/// Whether <see cref="ChatRequest.Extra"/> is sent. Those fields are llama-server sampling options that hosted
/// OpenAI-compatible services reject.
/// </param>
public sealed class OpenAiChatClient(
    HttpClient http,
    Uri endpoint,
    string? model = null,
    string? bearerToken = null,
    bool sendProviderExtras = true,
    bool connectionClose = true,
    IReadOnlyDictionary<string, object>? requestFields = null) : IChatCompletionClient
{
    public async Task<ChatCompletion> CompleteAsync(ChatRequest request, CancellationToken ct)
    {
        var clock = Stopwatch.StartNew();
        var messages = request.System is null
            ? new[] { new { role = "user", content = request.Prompt } }
            : [new { role = "system", content = request.System }, new { role = "user", content = request.Prompt }];
        var payload = new Dictionary<string, object>(sendProviderExtras ? request.Extra : new Dictionary<string, object>())
        {
            ["messages"] = messages,
            ["stream"] = true,
            ["stream_options"] = new { include_usage = true },
            ["temperature"] = request.Temperature,
            ["max_tokens"] = request.MaxTokens
        };
        if (model is not null)
            payload["model"] = model;
        foreach (var (field, value) in requestFields ?? new Dictionary<string, object>())
            payload[field] = value;
        using var message = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        // Local llama-server drops idle keep-alive sockets; Node.js/Express hosts (Bionic/LM Studio) need keep-alive.
        if (connectionClose)
            message.Headers.ConnectionClose = true;
        if (bearerToken is not null)
            message.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearerToken);
        using var response = await http.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false));
        var text = new StringBuilder();
        double? firstVisibleMs = null;
        var outputTokens = 0;
        var reasoningTokens = 0;
        string? finish = null;
        string? reportedModel = null;
        var done = false;
        while (await reader.ReadLineAsync(ct).ConfigureAwait(false) is { } line)
        {
            if (!line.StartsWith("data:", StringComparison.Ordinal))
                continue;

            var data = line[5..].Trim();
            if (data == "[DONE]")
            {
                done = true;
                break;
            }

            using var json = ParseEvent(data);
            var root = json.RootElement;
            if (root.TryGetProperty("model", out var served) && served.ValueKind == JsonValueKind.String &&
                served.GetString() is { Length: > 0 and <= 200 } identity)
                reportedModel = identity;
            if (root.TryGetProperty("error", out var error))
                throw new InvalidDataException("Inference server error: " + error);
            if (root.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
            {
                if (usage.TryGetProperty("completion_tokens", out var tokens))
                    outputTokens = tokens.GetInt32();
                if (usage.TryGetProperty("completion_tokens_details", out var details) && details.ValueKind == JsonValueKind.Object
                    && details.TryGetProperty("reasoning_tokens", out var thinking) && thinking.ValueKind == JsonValueKind.Number)
                    reasoningTokens = thinking.GetInt32();
            }
            if (!root.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
                continue;

            var choice = choices[0];
            if (choice.TryGetProperty("finish_reason", out var reason) && reason.ValueKind == JsonValueKind.String)
                finish = reason.GetString();
            if (choice.TryGetProperty("delta", out var delta) && delta.TryGetProperty("content", out var content)
                && content.ValueKind == JsonValueKind.String && content.GetString() is { Length: > 0 } chunk)
            {
                text.Append(chunk);
                if (!string.IsNullOrWhiteSpace(chunk))
                    firstVisibleMs ??= clock.Elapsed.TotalMilliseconds;
                request.OnDelta?.Invoke(chunk);
            }
        }

        if (!done || finish != "stop" || firstVisibleMs is null)
            throw new InvalidDataException($"Incomplete completion stream: done={done}, finish={finish ?? "missing"}.");

        return new ChatCompletion(text.ToString().Trim(), firstVisibleMs.Value, clock.Elapsed.TotalMilliseconds, outputTokens, reportedModel, reasoningTokens);
    }

    public async Task WarmPromptAsync(
        string systemPrompt,
        IReadOnlyDictionary<string, object>? extra = null,
        CancellationToken ct = default,
        string userPrefix = "目标：")
    {
        if (!sendProviderExtras || string.IsNullOrWhiteSpace(systemPrompt))
            return;

        var payload = new Dictionary<string, object>(extra ?? new Dictionary<string, object>())
        {
            ["messages"] = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrefix }
            },
            ["stream"] = false,
            ["temperature"] = 0,
            ["max_tokens"] = 1,
            ["cache_prompt"] = true
        };
        if (model is not null)
            payload["model"] = model;

        using var message = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        if (connectionClose)
            message.Headers.ConnectionClose = true;
        if (bearerToken is not null)
            message.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearerToken);

        using var response = await http.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        _ = await response.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
    }

    private static JsonDocument ParseEvent(string data)
    {
        try
        {
            return JsonDocument.Parse(data);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Malformed completion stream event.", ex);
        }
    }
}
