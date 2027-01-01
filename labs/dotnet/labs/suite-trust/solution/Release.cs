/// <summary>Accepted: the owner of the product knows the fault and releases with it.</summary>
public record Result(string Test, bool Passed, Cause? Cause = null, bool Accepted = false);

public record Parked(string Test, string Owner, DateOnly Since);

public static class Release
{
    /// <summary>
    /// The first rule that fits decides:
    /// 1. no results: "no-go: nothing ran"
    /// 2. a failure without a cause: "no-go: nobody knows why NAME is red"
    /// 3. a fault of the product that is not accepted: "no-go: NAME found a fault of the product"
    /// 4. otherwise "go"
    /// </summary>
    public static string Decide(Result[] results)
    {
        // lab:begin Step 4: four rules, and no percentage.
        if (results.Length == 0) return "no-go: nothing ran";
        var failed = results.Where(r => !r.Passed).ToArray();
        if (failed.FirstOrDefault(r => r.Cause is null) is { } unknown) return $"no-go: nobody knows why {unknown.Test} is red";
        if (failed.FirstOrDefault(r => r.Cause == Cause.Product && !r.Accepted) is { } fault) return $"no-go: {fault.Test} found a fault of the product";
        return "go";
        // lab:end
    }

    public static string[] Overdue(IEnumerable<Parked> parked, DateOnly today)
    {
        // lab:begin Step 5: an owner, and 14 days at most.
        return [.. parked.Where(p => string.IsNullOrWhiteSpace(p.Owner) || today.DayNumber - p.Since.DayNumber > 14).Select(p => p.Test)];
        // lab:end
    }
}
