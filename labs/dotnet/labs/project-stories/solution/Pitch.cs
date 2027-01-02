namespace ProjectStories;

public sealed record PitchDraft(string Text, string Cause, string OwnAction, string MeasuredDelta);
public readonly record struct PitchResult(int WordCount, bool WithinBudget, string[] MissingElements);

public static class Pitch
{
    public const int ThirtySecondBudget = 75;
    public const int TwoMinuteBudget = 300;

    public static PitchResult CheckBudget(PitchDraft draft, bool thirtySecond)
    {
        // lab:begin Enforce 75 words for 30-second pitches and 300 words for 2-minute pitches, and report any missing element among cause, own action, and measured delta.
        var budget = thirtySecond ? ThirtySecondBudget : TwoMinuteBudget;
        var words = CountWords(draft.Text);
        var missing = FindMissing(draft.Text, draft);
        return new PitchResult(words, words <= budget, missing);
        // lab:end
    }

    public static string Compress(PitchDraft draft, int maxWords)
    {
        // lab:begin Keep draft.Text when it already fits within maxWords and includes all three elements. Otherwise compress to Cause, OwnAction, and MeasuredDelta; throw ArgumentException if even the core exceeds maxWords.
        var text = draft.Text.Trim();
        if (CountWords(text) <= maxWords && FindMissing(text, draft).Length == 0)
            return text;

        var core = $"{draft.Cause.Trim()}. {draft.OwnAction.Trim()}. {draft.MeasuredDelta.Trim()}.";
        var coreWords = CountWords(core);
        if (coreWords > maxWords)
            throw new ArgumentException($"core pitch needs {coreWords} words, over budget {maxWords}", nameof(maxWords));

        return core;
        // lab:end
    }

    public static int CountWords(string text) =>
        string.IsNullOrWhiteSpace(text)
            ? 0
            : text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    private static string[] FindMissing(string text, PitchDraft draft)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(draft.Cause) || !text.Contains(draft.Cause.Trim(), StringComparison.OrdinalIgnoreCase))
            missing.Add("cause");
        if (string.IsNullOrWhiteSpace(draft.OwnAction) || !text.Contains(draft.OwnAction.Trim(), StringComparison.OrdinalIgnoreCase))
            missing.Add("own action");
        if (string.IsNullOrWhiteSpace(draft.MeasuredDelta) || !text.Contains(draft.MeasuredDelta.Trim(), StringComparison.OrdinalIgnoreCase))
            missing.Add("measured delta");
        return missing.ToArray();
    }
}
