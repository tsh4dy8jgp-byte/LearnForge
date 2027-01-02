using System.Text.RegularExpressions;

namespace ProjectStories;

public sealed record StarStory(string Slot, string Situation, string Task, string Action, string Result, string Metric);
public enum ClaimKind { ConcreteMechanism, VagueSymptom }
public readonly record struct OwnershipCheck(int ICount, int WeCount, bool HasPersonalDecision);

public static class Story
{
    public static readonly string[] CanonicalSlots =
    [
        "flaky-suite",
        "hard-bug",
        "technical-conflict",
        "coached-colleague",
        "decision-changed"
    ];

    private static readonly string[] MechanismMarkers =
    [
        "static driver",
        "shared db user",
        "missing await",
        "race condition",
        "shared temp file",
        "unclosed connection",
        "stale cache",
        "clock skew",
        "thread pool starvation"
    ];

    private static readonly string[] DecisionVerbs =
    [
        "decided", "replaced", "removed", "isolated", "wrote", "measured",
        "built", "chose", "proposed", "coached", "debugged", "reproduced"
    ];

    public static string[] MissingSlots(IEnumerable<StarStory> stories)
    {
        // lab:begin Return canonical slots (in CanonicalSlots order) that do not have a story with all five STAR+M fields filled in (non-whitespace). Match slot names case-insensitively.
        var complete = stories
            .Where(s =>
                !string.IsNullOrWhiteSpace(s.Situation) &&
                !string.IsNullOrWhiteSpace(s.Task) &&
                !string.IsNullOrWhiteSpace(s.Action) &&
                !string.IsNullOrWhiteSpace(s.Result) &&
                !string.IsNullOrWhiteSpace(s.Metric))
            .Select(s => s.Slot.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return CanonicalSlots.Where(slot => !complete.Contains(slot)).ToArray();
        // lab:end
    }

    public static ClaimKind ClassifyClaim(string text)
    {
        // lab:begin Return ConcreteMechanism when text names a concrete root-cause mechanism (e.g. static driver, shared DB user, missing await, race condition, etc.), otherwise VagueSymptom.
        if (string.IsNullOrWhiteSpace(text)) return ClaimKind.VagueSymptom;
        var lower = text.ToLowerInvariant();
        if (MechanismMarkers.Any(marker => lower.Contains(marker, StringComparison.Ordinal)))
            return ClaimKind.ConcreteMechanism;
        return ClaimKind.VagueSymptom;
        // lab:end
    }

    public static OwnershipCheck CheckOwnership(string actionText)
    {
        // lab:begin Count whole-word first-person singular (I/my/me) vs plural (we/our/us) pronouns case-insensitively, and set HasPersonalDecision when ICount > 0 and a concrete decision/action verb appears.
        var text = actionText ?? "";
        var iCount = SingularPronouns.Count(text);
        var weCount = PluralPronouns.Count(text);
        var lower = text.ToLowerInvariant();
        var hasVerb = DecisionVerbs.Any(verb => Regex.IsMatch(lower, $@"\b{Regex.Escape(verb)}\b"));
        return new OwnershipCheck(iCount, weCount, iCount > 0 && hasVerb);
        // lab:end
    }

    private static readonly Regex SingularPronouns = new(@"\b(I|my|me)\b", RegexOptions.IgnoreCase);
    private static readonly Regex PluralPronouns = new(@"\b(we|our|us)\b", RegexOptions.IgnoreCase);
}
