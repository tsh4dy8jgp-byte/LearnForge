namespace DeliveryMetrics;

public readonly record struct TestRunEntry(string Test, string Commit, bool Passed);
public readonly record struct FlakeRates(double FailureRatePerRun, double FlakyTestRate, double FlakyPairRate);

public readonly record struct MutantResult(string Id, bool Killed, bool LineCovered);
public readonly record struct MutationSummary(double LineCoverageRate, double MutationScore, int SurvivingMutants);

public static class Quality
{
    public static FlakeRates? ComputeFlakeRates(IEnumerable<TestRunEntry> runs)
    {
        // lab:begin Return null when empty. Otherwise compute failure rate per run, share of distinct tests with at least one flaky (test, commit) pair, and share of (test, commit) pairs that both passed and failed.
        var all = runs.ToArray();
        if (all.Length == 0) return null;

        var failureRatePerRun = (double)all.Count(r => !r.Passed) / all.Length;
        var pairs = all.GroupBy(r => (r.Test, r.Commit)).ToArray();
        var flakyPairs = pairs.Where(g => g.Any(r => r.Passed) && g.Any(r => !r.Passed)).ToArray();
        var distinctTests = all.Select(r => r.Test).Distinct().Count();
        var flakyTests = flakyPairs.Select(g => g.Key.Test).Distinct().Count();

        return new FlakeRates(
            failureRatePerRun,
            (double)flakyTests / distinctTests,
            (double)flakyPairs.Length / pairs.Length);
        // lab:end
    }

    public static MutationSummary? EvaluateMutation(IEnumerable<MutantResult> mutants)
    {
        // lab:begin Return null when empty. Otherwise compute line coverage rate, mutation score (killed / total), and surviving mutant count.
        var all = mutants.ToArray();
        if (all.Length == 0) return null;

        var lineCoverageRate = (double)all.Count(m => m.LineCovered) / all.Length;
        var killed = all.Count(m => m.Killed);
        var mutationScore = (double)killed / all.Length;
        return new MutationSummary(lineCoverageRate, mutationScore, all.Length - killed);
        // lab:end
    }

    public static bool IsLineCoverageMisleading(MutationSummary summary)
    {
        // lab:begin Return true when line coverage is 100% (1.0) yet at least one mutant survived.
        return summary.LineCoverageRate == 1.0 && summary.SurvivingMutants > 0;
        // lab:end
    }
}
