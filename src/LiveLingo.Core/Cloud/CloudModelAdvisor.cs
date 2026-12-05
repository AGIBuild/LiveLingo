using System.Text.RegularExpressions;
using LiveLingo.Core.Inference;

namespace LiveLingo.Core.Cloud;

/// <summary>One model a stage can pick on a cloud endpoint.</summary>
/// <param name="Listed">The provider's list contains it; false for pinned or hand-added names the list omits.</param>
public sealed record CloudModelChoice(string Id, bool Recommended, bool Snapshot, bool Listed, bool Manual, ProviderModel? Info);

/// <summary>
/// Which models a stage offers on an endpoint and which of them to recommend. The recommendation is a rule over the live
/// list (model names change every few months), except speech, where the app's own table decides what can be spoken to.
/// </summary>
public static partial class CloudModelAdvisor
{
    // qwen-flash, qwen3.8-flash, qwen4-flash ...: the cheapest main model, answers fast.
    [GeneratedRegex(@"^qwen(\d+(\.\d+)?)?-flash$", RegexOptions.CultureInvariant)]
    private static partial Regex Flash();

    // qwen-max, qwen3.8-max, qwen4-max ...: the flagship, for the stage where wording quality matters.
    [GeneratedRegex(@"^qwen(\d+(\.\d+)?)?-max$", RegexOptions.CultureInvariant)]
    private static partial Regex Max();

    // A dated copy of another model (qwen3.8-max-0902, qwen-plus-2025-09-11): fine to pin, never the first suggestion.
    [GeneratedRegex(@"-(\d{4}|\d{4}-\d{2}-\d{2})$", RegexOptions.CultureInvariant)]
    private static partial Regex Dated();

    /// <param name="listed">What the provider listed; null while unchecked or when the check failed.</param>
    /// <param name="manual">The names the user added by hand to this endpoint.</param>
    public static IReadOnlyList<CloudModelChoice> Choices(
        ModelStage stage, bool bailian, IReadOnlyList<ProviderModel>? listed, IEnumerable<string> manual)
    {
        var byId = (listed ?? []).GroupBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var offered = !bailian ? []
            : stage == ModelStage.Speech
                ? byId.Values.Where(m => SpeechCloudRoute.IsBailianSpeechModel(m.Id)).ToList()
                : byId.Values.Where(m => m.Capabilities.Contains("TG")).ToList();

        var recommended = Recommended(stage, offered);
        var choices = new List<CloudModelChoice>();

        // Unlisted but callable: the list is not authoritative, so the app's table decides for speech.
        if (bailian && stage == ModelStage.Speech)
            Add(SpeechCloudRoute.QwenAudio31MessageModel, byUser: false);

        foreach (var id in recommended)
            Add(id, byUser: false);
        foreach (var model in offered.OrderBy(m => Dated().IsMatch(m.Id)).ThenByDescending(m => m.Published).ThenBy(m => m.Id, StringComparer.Ordinal))
            Add(model.Id, byUser: false);
        foreach (var id in manual)
            Add(id, byUser: true);
        return choices;

        void Add(string id, bool byUser)
        {
            if (choices.Any(c => string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase)))
                return;
            byId.TryGetValue(id, out var info);
            choices.Add(new CloudModelChoice(
                id,
                Recommended: stage == ModelStage.Speech
                    ? string.Equals(id, SpeechCloudRoute.QwenAudio31MessageModel, StringComparison.OrdinalIgnoreCase)
                    : recommended.Contains(id),
                Dated().IsMatch(id),
                Listed: info is not null,
                Manual: byUser,
                info));
        }
    }

    private static IReadOnlyList<string> Recommended(ModelStage stage, IReadOnlyList<ProviderModel> offered)
    {
        string? Latest(Regex family) => offered
            .Where(m => family.IsMatch(m.Id))
            .OrderByDescending(m => m.Published).ThenByDescending(m => m.Id, StringComparer.Ordinal)
            .Select(m => m.Id).FirstOrDefault();

        return stage switch
        {
            ModelStage.Cleaner => new[] { Latest(Flash()) }.OfType<string>().ToArray(),
            ModelStage.Translator => new[] { Latest(Flash()), Latest(Max()) }.OfType<string>().ToArray(),
            _ => []
        };
    }
}
