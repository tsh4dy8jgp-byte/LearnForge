public record Run(string Test, string Commit, bool Passed);

/// <summary>Why a test was red. null means that nobody has found out.</summary>
public enum Cause { Product, Test, Environment }

public static class Trust
{
    public static string[] Flaky(IEnumerable<Run> runs)
    {
        // lab:begin Step 1: both colours, and the same code.
        return [.. runs.GroupBy(r => (r.Test, r.Commit)).Where(g => g.Any(r => r.Passed) && g.Any(r => !r.Passed)).Select(g => g.Key.Test).Distinct().Order(StringComparer.Ordinal)];
        // lab:end
    }

    /// <summary>rate 0.005 means that a test fails for no reason in 0.5% of its runs.</summary>
    public static double ChanceOfGreen(int tests, double rate)
    {
        // lab:begin Step 2: all at the same time.
        return Math.Pow(1 - rate, tests);
        // lab:end
    }

    public static double? FalseAlarms(IEnumerable<Cause?> failures)
    {
        // lab:begin Step 3: only failures that somebody has explained.
        var explained = failures.Where(c => c is not null).ToArray();
        return explained.Length == 0 ? null : (double)explained.Count(c => c != Cause.Product) / explained.Length;
        // lab:end
    }
}
