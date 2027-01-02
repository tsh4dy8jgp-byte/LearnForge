using Labs.Checks;
using Check = Labs.Checks.Check;

public static class Step1
{
    public static void Run()
    {
        var ranked = ReviewAndMetrics.RankedFaults;
        Check.Equal(4, ranked.Distinct().Count(), "all 4 distinct fault kinds ranked", "ReviewAndMetrics.RankedFaults");
        Check.Sequence(
            [FaultKind.AsyncVoid, FaultKind.SwallowedException],
            ranked.Take(2).Order(),
            "silent-green faults ranked first",
            "ReviewAndMetrics.RankedFaults");
        Check.Equal(FaultKind.SharedState, ranked[2], "shared-state flake ranked third", "ReviewAndMetrics.RankedFaults");
        Check.Equal(FaultKind.WeakAssertionName, ranked[3], "weak assertion name ranked last", "ReviewAndMetrics.RankedFaults");
    }
}

public static class Step2
{
    public static void Run()
    {
        var t0 = new DateTimeOffset(2027, 1, 2, 1, 0, 0, TimeSpan.Zero);
        RunSample[] samples =
        [
            new("T1", "c1", t0, false),
            new("T1", "c1", t0.AddMinutes(4), true),
            new("T2", "c1", t0, false),
            new("T2", "c1", t0.AddMinutes(10), true),
            new("T3", "c2", t0, true),
            new("T4", "c2", t0, false)
        ];

        var metrics = ReviewAndMetrics.ComputeFlaky(samples);
        Check.Equal(2, metrics.FlakyPairs, "flaky (test, commit) pair count", "ReviewAndMetrics.ComputeFlaky");
        Check.Equal(4, metrics.TotalPairs, "total (test, commit) pair count", "ReviewAndMetrics.ComputeFlaky");
        Check.That(Math.Abs(metrics.FlakyPairRate - 0.5) < 0.0001, "flaky pair rate is 0.5", $"{metrics.FlakyPairRate}", "ReviewAndMetrics.ComputeFlaky");
        Check.Equal(TimeSpan.FromMinutes(7), metrics.MedianRecoveryTime, "median recovery time (avg of 4m and 10m = 7m)", "ReviewAndMetrics.ComputeFlaky");
    }
}

public static class Step3
{
    public static void Run()
    {
        var record = new TraceRecord(
            new Dictionary<string, string>
            {
                ["Authorization"] = "Bearer secret-jwt-123",
                ["X-Api-Key"] = "key-xyz-999",
                ["Cookie"] = "session=abc",
                ["Content-Type"] = "application/json"
            },
            "{\"user\":\"alice\",\"token\":\"tok-1\",\"access_token\":\"acc-2\"}");

        var scrubbed = ReviewAndMetrics.ScrubSecrets(record);
        Check.Equal("[REDACTED]", scrubbed.Headers["Authorization"], "Authorization header redacted", "ReviewAndMetrics.ScrubSecrets");
        Check.Equal("[REDACTED]", scrubbed.Headers["X-Api-Key"], "X-Api-Key header redacted", "ReviewAndMetrics.ScrubSecrets");
        Check.Equal("[REDACTED]", scrubbed.Headers["Cookie"], "Cookie header redacted", "ReviewAndMetrics.ScrubSecrets");
        Check.Equal("application/json", scrubbed.Headers["Content-Type"], "non-secret header preserved", "ReviewAndMetrics.ScrubSecrets");
        Check.That(!scrubbed.BodyJson.Contains("tok-1") && !scrubbed.BodyJson.Contains("acc-2"), "JSON secret values removed", scrubbed.BodyJson, "ReviewAndMetrics.ScrubSecrets");
        Check.That(scrubbed.BodyJson.Contains("alice") && scrubbed.BodyJson.Contains("[REDACTED]"), "non-secret JSON field kept and secrets redacted", scrubbed.BodyJson, "ReviewAndMetrics.ScrubSecrets");
    }
}

public static class Step4
{
    public static void Run()
    {
        var dropped = ReviewAndMetrics.CheckTestCountDrop(94, 100);
        Check.Equal(true, dropped.DropDetected, "94/100 (6% drop) flags DropDetected", "ReviewAndMetrics.CheckTestCountDrop");
        Check.That(Math.Abs(dropped.DropPercent - 6.0) < 0.0001, "drop percent is 6.0", $"{dropped.DropPercent}", "ReviewAndMetrics.CheckTestCountDrop");

        var exact = ReviewAndMetrics.CheckTestCountDrop(95, 100);
        Check.Equal(false, exact.DropDetected, "exact 5% drop (95/100) must not flag >5% drop", "ReviewAndMetrics.CheckTestCountDrop");

        var growth = ReviewAndMetrics.CheckTestCountDrop(105, 100);
        Check.Equal(false, growth.DropDetected, "test count increase must not flag drop", "ReviewAndMetrics.CheckTestCountDrop");
    }
}
