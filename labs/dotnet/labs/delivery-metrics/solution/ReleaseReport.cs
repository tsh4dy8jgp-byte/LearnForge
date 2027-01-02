namespace DeliveryMetrics;

public enum SummaryStat { Mean, Median, P85 }

public readonly record struct MetricClaim(
    string Name,
    double Value,
    int? Denominator,
    string? StartClock,
    string? EndClock,
    SummaryStat ReportedAs,
    SummaryStat ComputedAs);

public readonly record struct ReportValidation(bool IsValid, string[] Issues);

public static class ReleaseReport
{
    public static readonly string[] RequiredMetrics =
    [
        "lead-time",
        "change-fail-rate",
        "recovery-time",
        "deployment-frequency"
    ];

    public static ReportValidation Validate(IEnumerable<MetricClaim> claims)
    {
        // lab:begin Validate the 4 required monthly release metrics: report missing metrics, missing/non-positive denominators, missing start/end clock definitions, and ReportedAs vs ComputedAs mismatches.
        var all = claims.ToArray();
        var issues = new List<string>();

        foreach (var required in RequiredMetrics)
        {
            if (!all.Any(c => string.Equals(c.Name, required, StringComparison.OrdinalIgnoreCase)))
                issues.Add($"missing metric: {required}");
        }

        foreach (var claim in all)
        {
            if (claim.Denominator is null or <= 0)
                issues.Add($"{claim.Name}: missing or non-positive denominator");

            if (string.IsNullOrWhiteSpace(claim.StartClock) || string.IsNullOrWhiteSpace(claim.EndClock))
                issues.Add($"{claim.Name}: missing start/end clock definition");

            if (claim.ReportedAs != claim.ComputedAs)
                issues.Add($"{claim.Name}: label mismatch (reported {claim.ReportedAs}, computed {claim.ComputedAs})");
        }

        return new ReportValidation(issues.Count == 0, issues.ToArray());
        // lab:end
    }
}
