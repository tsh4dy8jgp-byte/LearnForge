namespace LearnForge.Core;

public static class CrossCheckRunner
{
    // Identifiers never contain these separators, so the key is unambiguous.
    internal static string Key(IReadOnlyDictionary<string, string> choice) =>
        string.Join('|', choice.OrderBy(c => c.Key, StringComparer.Ordinal).Select(c => c.Key + "=" + c.Value));

    // Nothing runs: this looks up the author's row for the chosen parts.
    public static CrossCheckResult Run(Question question, IReadOnlyDictionary<string, string> choice)
    {
        var check = question.CrossCheck ?? throw new ArgumentException("This question is not a cross-check.");
        var key = Key(choice);
        var outcome = check.Outcomes.FirstOrDefault(o => Key(o.Choice) == key) ?? throw new ArgumentException("Choose an option for every part.");
        return new(outcome.Results.All(r => r.Status == SituationStatus.Right), outcome.Results,
            check.Parts.Select(p => new CrossCheckPartResult(p.SlotId, question.Grading.Matches![p.SlotId] == choice[p.SlotId], p.Feedback[choice[p.SlotId]])).ToArray());
    }
}
