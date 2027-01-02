public sealed record ModelRun(string PromptId, int RunIndex, bool Passed);

public sealed record PromptScore(
    string PromptId,
    int Passed,
    int Total,
    double PassRate,
    bool MeetsThreshold);

/// <summary>Evaluates recorded AI outputs across N runs using a pass-rate threshold.</summary>
public static class RunEvaluator
{
    public static PromptScore[] Score(IEnumerable<ModelRun> runs, double threshold)
    {
        // lab:begin Step 6: compute PassRate across all runs per PromptId and require PassRate >= threshold (never trust 1 lucky run).
        // lab:give return [];
        return runs
            .GroupBy(r => r.PromptId, StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g =>
            {
                var total = g.Count();
                var passed = g.Count(r => r.Passed);
                var passRate = total == 0 ? 0.0 : (double)passed / total;
                var meets = total > 0 && passRate >= threshold;
                return new PromptScore(g.Key, passed, total, passRate, meets);
            })
            .ToArray();
        // lab:end
    }
}
