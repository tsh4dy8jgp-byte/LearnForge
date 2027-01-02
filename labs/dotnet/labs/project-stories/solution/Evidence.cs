namespace ProjectStories;

public readonly record struct MetricSample(string Environment, int Runs, double Value,
    string Population = "checkout", string Policy = "first attempt", string Window = "weekly");
public readonly record struct DeltaCheck(bool Comparable, string Reason);
public sealed record DecisionRecord(string Chosen, string? RejectedAlternative, string? TradeOffPrice);

public static class Evidence
{
    public static DeltaCheck CheckBeforeAfter(MetricSample? before, MetricSample after)
    {
        // lab:begin Require a baseline, positive sample sizes, the same environment (case insensitive), population, retry policy and window definition.
        if (before is null)
            return new DeltaCheck(false, "missing baseline");

        if (before.Value.Runs <= 0 || after.Runs <= 0)
            return new DeltaCheck(false, "non-positive run count");

        if (!string.Equals(before.Value.Environment, after.Environment, StringComparison.OrdinalIgnoreCase))
            return new DeltaCheck(false, $"environment mismatch: {before.Value.Environment} vs {after.Environment}");

        if (before.Value.Population != after.Population || before.Value.Policy != after.Policy || before.Value.Window != after.Window)
            return new DeltaCheck(false, "denominator definition changed");

        return new DeltaCheck(true, $"comparable rates for {before.Value.Runs} and {after.Runs} runs on {after.Environment}");
        // lab:end
    }

    public static string[] CheckDecision(DecisionRecord decision)
    {
        // lab:begin Return issues for missing chosen approach, missing rejected alternative, rejected alternative equal to chosen (case-insensitive), or missing trade-off/price.
        var issues = new List<string>();

        if (string.IsNullOrWhiteSpace(decision.Chosen))
            issues.Add("missing chosen approach");

        if (string.IsNullOrWhiteSpace(decision.RejectedAlternative))
            issues.Add("missing rejected alternative");
        else if (!string.IsNullOrWhiteSpace(decision.Chosen) &&
                 string.Equals(decision.Chosen.Trim(), decision.RejectedAlternative.Trim(), StringComparison.OrdinalIgnoreCase))
            issues.Add("rejected alternative matches chosen approach");

        if (string.IsNullOrWhiteSpace(decision.TradeOffPrice))
            issues.Add("missing trade-off or price");

        return issues.ToArray();
        // lab:end
    }
}
