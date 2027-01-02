using System.Globalization;

/// <summary>
/// Produces a 5-line team release summary:
/// - Line 1: "Status: HOLD|CAUTION|GO | passed=P failed=F skipped=S"
///           (HOLD if failed > 0 or executed drop > 5%; CAUTION if flakes > 0; otherwise GO)
/// - Line 2: "Executed: E/B (delta%)" plus " | DROP >5%" when (B - E) / B > 0.05
/// - Line 3: "Attempts: first-attempt=X after-retry=Y"
/// - Line 4: "Top cluster: <signature> (<count>)" or "Top cluster: none"
/// - Line 5: "Trace IDs: <id1, id2>" or "Trace IDs: none" (distinct valid trace IDs from failed tests in the top cluster)
/// </summary>
public static class ReleaseSummary
{
    public static string Build(MergedReport merged, AttemptSummary attempts, int baselineExecuted)
    {
        // lab:begin Challenge: return the exact 5-line release summary matching the contract above.
        // lab:give return "";
        var executed = merged.Passed + merged.Failed;
        var dropPercent = baselineExecuted > 0
            ? (double)(baselineExecuted - executed) / baselineExecuted * 100.0
            : 0.0;
        var dropFlagged = dropPercent > 5.0;
        var flakeCount = attempts.PassedAfterRetry.Length;

        var status = merged.Failed > 0 || dropFlagged
            ? "HOLD"
            : flakeCount > 0
                ? "CAUTION"
                : "GO";

        var deltaPct = baselineExecuted > 0
            ? ((double)(executed - baselineExecuted) / baselineExecuted * 100.0).ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture)
            : "0.0";

        var clusters = FailureClusterer.Cluster(merged.Results);
        var topCluster = clusters.FirstOrDefault();

        var traceIds = topCluster is null
            ? []
            : merged.Results
                .Where(r => r.Outcome.Equals("Failed", StringComparison.OrdinalIgnoreCase)
                            && FailureClusterer.Normalize(r.ErrorMessage ?? "unknown error") == topCluster.Signature)
                .Select(r => TraceCorrelator.ExtractTraceId(r.TraceParent))
                .Where(id => id is not null)
                .Cast<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToArray();

        var lines = new[]
        {
            $"Status: {status} | passed={merged.Passed} failed={merged.Failed} skipped={merged.Skipped}",
            $"Executed: {executed}/{baselineExecuted} ({deltaPct}%)" + (dropFlagged ? " | DROP >5%" : ""),
            $"Attempts: first-attempt={attempts.PassedFirstAttempt.Length} after-retry={flakeCount}",
            topCluster is null
                ? "Top cluster: none"
                : $"Top cluster: {topCluster.Signature} ({topCluster.Count})",
            traceIds.Length == 0
                ? "Trace IDs: none"
                : $"Trace IDs: {string.Join(", ", traceIds)}"
        };

        return string.Join("\n", lines);
        // lab:end
    }
}
