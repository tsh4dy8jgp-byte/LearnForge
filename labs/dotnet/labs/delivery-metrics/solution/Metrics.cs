namespace DeliveryMetrics;

public readonly record struct Change(string Id, DateTimeOffset CommittedAt, DateTimeOffset DeployedAt);
public readonly record struct LeadTimeSummary(double MedianMinutes, double P85Minutes);
public readonly record struct Deployment(string Id, bool Failed);
public readonly record struct RecoverySummary(double MeanMinutes, double MedianMinutes);

public static class Metrics
{
    public static LeadTimeSummary? LeadTime(IEnumerable<Change> changes)
    {
        // lab:begin Return null when empty, reject DeployedAt < CommittedAt with ArgumentException, then return median and nearest-rank P85 minutes.
        var all = changes.ToArray();
        if (all.Length == 0) return null;
        if (all.Any(c => c.DeployedAt < c.CommittedAt))
            throw new ArgumentException("deployment timestamp cannot precede commit timestamp", nameof(changes));

        var sorted = all.Select(c => (c.DeployedAt - c.CommittedAt).TotalMinutes).OrderBy(m => m).ToArray();
        var median = PercentileMedian(sorted);
        var p85 = sorted[(int)Math.Ceiling(0.85 * sorted.Length) - 1];
        return new LeadTimeSummary(median, p85);
        // lab:end
    }

    public static double? ChangeFailRate(IEnumerable<Deployment> deployments)
    {
        // lab:begin Return failed / total as a double, or null when there are no deployments.
        var all = deployments.ToArray();
        if (all.Length == 0) return null;
        var failed = all.Count(d => d.Failed);
        return (double)failed / all.Length;
        // lab:end
    }

    public static RecoverySummary? RecoveryTime(IEnumerable<double> incidentMinutes)
    {
        // lab:begin Return null when empty, reject negative minutes with ArgumentException, then return both mean and median recovery minutes.
        var all = incidentMinutes.ToArray();
        if (all.Length == 0) return null;
        if (all.Any(m => m < 0))
            throw new ArgumentException("recovery time cannot be negative", nameof(incidentMinutes));

        var sorted = all.OrderBy(m => m).ToArray();
        var mean = sorted.Average();
        var median = PercentileMedian(sorted);
        return new RecoverySummary(mean, median);
        // lab:end
    }

    private static double PercentileMedian(double[] sorted) =>
        sorted.Length % 2 == 1
            ? sorted[sorted.Length / 2]
            : (sorted[sorted.Length / 2 - 1] + sorted[sorted.Length / 2]) / 2.0;
}
