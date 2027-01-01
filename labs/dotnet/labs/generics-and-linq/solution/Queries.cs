public sealed record Run(string Test, string Suite, string Commit, bool Passed, int Ms);

public sealed record SuiteSummary(string Suite, int Total, int Failed, double AverageMs);

public static class Queries
{
    /// <summary>Creates test data with default values and lets the test change what it cares about.</summary>
    // lab:begin Step 1: one generic method for every class with a constructor without parameters.
    // lab:give public static T Build<T>(Action<T>? change = null)
    // lab:give {
    // lab:give     throw new NotImplementedException();
    // lab:give }
    public static T Build<T>(Action<T>? change = null) where T : class, new()
    {
        var item = new T();
        change?.Invoke(item);
        return item;
    }
    // lab:end

    /// <summary>The item with the highest key. The first one wins a tie. An empty sequence is an InvalidOperationException.</summary>
    // lab:begin Step 2: compare keys of any type that can be ordered. This needs a constraint.
    // lab:give public static T Highest<T, TKey>(IEnumerable<T> items, Func<T, TKey> key)
    // lab:give {
    // lab:give     throw new NotImplementedException();
    // lab:give }
    public static T Highest<T, TKey>(IEnumerable<T> items, Func<T, TKey> key) where TKey : IComparable<TKey>
    {
        using var all = items.GetEnumerator();
        if (!all.MoveNext()) throw new InvalidOperationException("There is no highest item in an empty sequence.");
        var (best, bestKey) = (all.Current, key(all.Current));
        while (all.MoveNext())
            if (key(all.Current) is var next && next.CompareTo(bestKey) > 0) (best, bestKey) = (all.Current, next);
        return best;
    }
    // lab:end

    /// <summary>Tests that both passed and failed on the same commit, sorted by name.</summary>
    public static string[] Flaky(IEnumerable<Run> runs)
    {
        // lab:begin Step 3: group by test and commit together.
        return runs.GroupBy(r => (r.Test, r.Commit))
            .Where(g => g.Any(r => r.Passed) && g.Any(r => !r.Passed))
            .Select(g => g.Key.Test).Distinct().Order(StringComparer.Ordinal).ToArray();
        // lab:end
    }

    /// <summary>One line for each suite, the suite with the most failures first, then by name.</summary>
    public static SuiteSummary[] Summarize(IEnumerable<Run> runs)
    {
        // lab:begin Step 4: group, then aggregate each group.
        return runs.GroupBy(r => r.Suite)
            .Select(g => new SuiteSummary(g.Key, g.Count(), g.Count(r => !r.Passed), g.Average(r => r.Ms)))
            .OrderByDescending(s => s.Failed).ThenBy(s => s.Suite, StringComparer.Ordinal).ToArray();
        // lab:end
    }

    /// <summary>"login: passed", "pay: failed" or "export: not run", in the order of the plan. The last run of a test counts.</summary>
    public static string[] AgainstPlan(IEnumerable<string> planned, IEnumerable<Run> runs)
    {
        // lab:begin Step 5: planned tests without a run must not disappear.
        var last = runs.GroupBy(r => r.Test).ToDictionary(g => g.Key, g => g.Last());
        return planned.Select(test => $"{test}: {(last.TryGetValue(test, out var run) ? run.Passed ? "passed" : "failed" : "not run")}").ToArray();
        // lab:end
    }

    /// <summary>Splits the runs while reading the source only once: it may be a slow download.</summary>
    public static (List<Run> Passed, List<Run> Failed) Split(IEnumerable<Run> runs)
    {
        // lab:begin Step 6: two Where calls would read the source twice.
        var both = runs.ToLookup(r => r.Passed);
        return (both[true].ToList(), both[false].ToList());
        // lab:end
    }

    /// <summary>The nearest-rank percentile: the smallest value that at least percent % of the values do not exceed.</summary>
    public static int Percentile(IEnumerable<int> values, int percent)
    {
        // lab:begin Step 7: sort, then find the rank. Ranks start at 1.
        var sorted = values.Order().ToArray();
        if (sorted.Length == 0) throw new ArgumentException("A percentile needs at least one value.", nameof(values));
        var rank = (int)Math.Ceiling(percent / 100m * sorted.Length);
        return sorted[Math.Max(rank, 1) - 1];
        // lab:end
    }
}
