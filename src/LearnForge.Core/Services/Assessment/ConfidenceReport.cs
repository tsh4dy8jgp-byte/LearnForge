namespace LearnForge.Core;

public static class ConfidenceReport
{
    // One band for each level the learner used. Null when no answer carries a confidence, as in attempts from before it existed.
    public static ConfidenceBand[]? Build(IReadOnlyDictionary<string, Answer> answers, IReadOnlyDictionary<string, Grade> grades)
    {
        var bands = answers.Where(a => a.Value.Confidence is not null && a.Value.HasResponse && grades.ContainsKey(a.Key))
            .GroupBy(a => a.Value.Confidence!.Value).OrderByDescending(g => g.Key)
            .Select(g => new ConfidenceBand(g.Key, g.Count(), g.Count(a => grades[a.Key].FullyCorrect))).ToArray();
        return bands.Length == 0 ? null : bands;
    }
}
