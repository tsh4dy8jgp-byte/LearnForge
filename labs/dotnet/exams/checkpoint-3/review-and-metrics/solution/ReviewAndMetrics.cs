using System.Text.RegularExpressions;

public enum FaultKind
{
    AsyncVoid,
    SwallowedException,
    SharedState,
    WeakAssertionName
}

public sealed record RunSample(string TestName, string CommitSha, DateTimeOffset Timestamp, bool Passed);

public sealed record FlakyMetrics(int FlakyPairs, int TotalPairs, double FlakyPairRate, TimeSpan MedianRecoveryTime);

public sealed record TraceRecord(IReadOnlyDictionary<string, string> Headers, string BodyJson);

public sealed record DropReport(int Executed, int Baseline, double DropPercent, bool DropDetected);

public static class ReviewAndMetrics
{
    private static readonly Regex SecretJsonField = new(@"""(token|access_token)""\s*:\s*""[^""]*""", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // lab:begin Step 1: rank all four faults with silent-green faults first, shared-state flake next, readability last.
    // lab:give public static readonly FaultKind[] RankedFaults = [];
    public static readonly FaultKind[] RankedFaults = [FaultKind.AsyncVoid, FaultKind.SwallowedException, FaultKind.SharedState, FaultKind.WeakAssertionName];
    // lab:end

    public static FlakyMetrics ComputeFlaky(IEnumerable<RunSample> samples)
    {
        // lab:begin Step 2: compute flaky (TestName, CommitSha) pair rate and median recovery time.
        // lab:give return new(0, 0, 0.0, TimeSpan.Zero);
        var groups = samples.GroupBy(s => (s.TestName, s.CommitSha)).ToArray();
        var totalPairs = groups.Length;
        var recoveries = new List<TimeSpan>();

        foreach (var group in groups)
        {
            var ordered = group.OrderBy(s => s.Timestamp).ToArray();
            var hasFail = ordered.Any(s => !s.Passed);
            var hasPass = ordered.Any(s => s.Passed);
            if (!hasFail || !hasPass) continue;

            var firstFail = ordered.First(s => !s.Passed);
            var recovery = ordered.FirstOrDefault(s => s.Passed && s.Timestamp >= firstFail.Timestamp);
            if (recovery is not null)
                recoveries.Add(recovery.Timestamp - firstFail.Timestamp);
            else
                recoveries.Add(TimeSpan.Zero);
        }

        var flakyCount = recoveries.Count;
        var rate = totalPairs == 0 ? 0.0 : (double)flakyCount / totalPairs;
        TimeSpan median;
        if (recoveries.Count == 0)
        {
            median = TimeSpan.Zero;
        }
        else
        {
            var sorted = recoveries.OrderBy(t => t).ToArray();
            var mid = sorted.Length / 2;
            median = sorted.Length % 2 == 1
                ? sorted[mid]
                : TimeSpan.FromTicks((sorted[mid - 1].Ticks + sorted[mid].Ticks) / 2);
        }

        return new(flakyCount, totalPairs, rate, median);
        // lab:end
    }

    private static readonly HashSet<string> SecretHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization",
        "X-Api-Key",
        "Cookie"
    };

    public static TraceRecord ScrubSecrets(TraceRecord record)
    {
        // lab:begin Step 3: redact Authorization, X-Api-Key, Cookie headers and JSON token/access_token fields.
        // lab:give return record;
        var cleanHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in record.Headers)
            cleanHeaders[key] = SecretHeaders.Contains(key) ? "[REDACTED]" : value;

        var cleanBody = SecretJsonField.Replace(record.BodyJson, "\"$1\":\"[REDACTED]\"");
        return new(cleanHeaders, cleanBody);
        // lab:end
    }

    public static DropReport CheckTestCountDrop(int executed, int baseline)
    {
        // lab:begin Step 4: flag DropDetected only when executed drops strictly more than 5% below baseline.
        // lab:give return new(executed, baseline, 0.0, false);
        var dropPercent = baseline <= 0 ? 0.0 : (double)(baseline - executed) / baseline * 100.0;
        var dropDetected = dropPercent > 5.0;
        return new(executed, baseline, dropPercent, dropDetected);
        // lab:end
    }
}
