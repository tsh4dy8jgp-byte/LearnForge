using DeliveryMetrics;
using Labs.Checks;

public static class Step1
{
    public static void Run()
    {
        var start = new DateTimeOffset(2027, 1, 1, 8, 0, 0, TimeSpan.Zero);
        Change[] changes =
        [
            new("c1", start, start.AddMinutes(20)),
            new("c2", start, start.AddMinutes(30)),
            new("c3", start, start.AddMinutes(40)),
            new("c4", start, start.AddMinutes(50)),
            new("c5", start, start.AddMinutes(60)),
            new("c6", start, start.AddMinutes(70)),
            new("c7", start, start.AddMinutes(80)),
            new("c8", start, start.AddMinutes(90)),
            new("c9", start, start.AddMinutes(100)),
            new("c10", start, start.AddMinutes(600))
        ];

        var summary = Metrics.LeadTime(changes);
        Check.That(summary is not null, "non-null lead-time summary", "null", "Metrics.LeadTime");
        Check.Equal(65.0, summary!.Value.MedianMinutes, "median lead time for 10 changes", "Metrics.LeadTime");
        Check.Equal(100.0, summary.Value.P85Minutes, "nearest-rank P85 lead time for 10 changes (ceil(0.85 * 10) = 9th)", "Metrics.LeadTime");
        Check.Equal(null, Metrics.LeadTime([]), "empty change list returns null", "Metrics.LeadTime");
        Check.Throws<ArgumentException>(() => Metrics.LeadTime([new("bad", start, start.AddMinutes(-5))]), "deployment before commit throws ArgumentException", "Metrics.LeadTime");
    }
}

public static class Step2
{
    public static void Run()
    {
        Deployment[] deployments = [new("d1", false), new("d2", true), new("d3", false), new("d4", false)];
        Check.Equal(0.25, Metrics.ChangeFailRate(deployments), "change fail rate for 1 failed of 4 deployments", "Metrics.ChangeFailRate");
        Check.Equal(0.0, Metrics.ChangeFailRate([new("d1", false), new("d2", false)]), "change fail rate when all deployments succeed", "Metrics.ChangeFailRate");
        Check.Equal(null, Metrics.ChangeFailRate([]), "change fail rate with zero deployments guards divide-by-zero", "Metrics.ChangeFailRate");
    }
}

public static class Step3
{
    public static void Run()
    {
        var skewed = Metrics.RecoveryTime([10, 12, 15, 18, 600]);
        Check.That(skewed is not null, "non-null recovery summary", "null", "Metrics.RecoveryTime");
        Check.Equal(131.0, skewed!.Value.MeanMinutes, "mean recovery time on skewed incidents [10, 12, 15, 18, 600]", "Metrics.RecoveryTime");
        Check.Equal(15.0, skewed.Value.MedianMinutes, "median recovery time on skewed incidents [10, 12, 15, 18, 600]", "Metrics.RecoveryTime");
        Check.Equal(null, Metrics.RecoveryTime([]), "empty incident list returns null", "Metrics.RecoveryTime");
        Check.Throws<ArgumentException>(() => Metrics.RecoveryTime([10, -1]), "negative recovery time throws ArgumentException", "Metrics.RecoveryTime");
    }
}

public static class Step4
{
    public static void Run()
    {
        TestRunEntry[] runs =
        [
            new("pay", "c1", true),
            new("pay", "c1", false),
            new("pay", "c2", true),
            new("login", "c1", false),
            new("login", "c2", true),
            new("cart", "c1", true),
            new("cart", "c2", true),
            new("search", "c1", false)
        ];

        // 8 runs total, 3 failures -> 0.375
        // 4 distinct tests (pay, login, cart, search); only pay flipped on same commit (c1) -> 1/4 = 0.25
        // 7 (test, commit) pairs; only (pay, c1) flipped -> 1/7 ≈ 0.1429
        var rates = Quality.ComputeFlakeRates(runs);
        Check.That(rates is not null, "non-null flake rates", "null", "Quality.ComputeFlakeRates");
        Check.Equal(0.375, Math.Round(rates!.Value.FailureRatePerRun, 4), "failure rate per run (3 of 8)", "Quality.ComputeFlakeRates");
        Check.Equal(0.25, Math.Round(rates.Value.FlakyTestRate, 4), "flaky tests out of distinct tests on the same commit (1 of 4)", "Quality.ComputeFlakeRates");
        Check.Equal(0.1429, Math.Round(rates.Value.FlakyPairRate, 4), "flaky rate per (test, commit) pair (1 of 7)", "Quality.ComputeFlakeRates");
        Check.Equal(null, Quality.ComputeFlakeRates([]), "empty run list returns null", "Quality.ComputeFlakeRates");
    }
}

public static class Step5
{
    public static void Run()
    {
        MutantResult[] mutants =
        [
            new("m1", Killed: true, LineCovered: true),
            new("m2", Killed: true, LineCovered: true),
            new("m3", Killed: true, LineCovered: true),
            new("m4", Killed: false, LineCovered: true)
        ];

        var summary = Quality.EvaluateMutation(mutants);
        Check.That(summary is not null, "non-null mutation summary", "null", "Quality.EvaluateMutation");
        Check.Equal(1.0, summary!.Value.LineCoverageRate, "line coverage rate (4 of 4 covered)", "Quality.EvaluateMutation");
        Check.Equal(0.75, summary.Value.MutationScore, "mutation score (3 of 4 killed)", "Quality.EvaluateMutation");
        Check.Equal(1, summary.Value.SurvivingMutants, "surviving mutant count", "Quality.EvaluateMutation");
        Check.Equal(true, Quality.IsLineCoverageMisleading(summary.Value), "100% line coverage with 1 surviving mutant is misleading", "Quality.IsLineCoverageMisleading");
        Check.Equal(false, Quality.IsLineCoverageMisleading(new(1.0, 1.0, 0)), "100% line coverage with 0 surviving mutants is not misleading", "Quality.IsLineCoverageMisleading");
        Check.Equal(null, Quality.EvaluateMutation([]), "empty mutant list returns null", "Quality.EvaluateMutation");
    }
}

public static class Step6
{
    public static void Run()
    {
        MetricClaim[] valid =
        [
            new("lead-time", 65, 10, "commit merged", "prod deployed", SummaryStat.Median, SummaryStat.Median),
            new("change-fail-rate", 0.1, 20, "deploy started", "incident opened", SummaryStat.Mean, SummaryStat.Mean),
            new("recovery-time", 15, 5, "alert fired", "service restored", SummaryStat.Median, SummaryStat.Median),
            new("deployment-frequency", 20, 30, "month start", "month end", SummaryStat.Mean, SummaryStat.Mean)
        ];

        var ok = ReleaseReport.Validate(valid);
        Check.Equal(true, ok.IsValid, "complete 4-metric report is valid", "ReleaseReport.Validate");
        Check.Sequence([], ok.Issues, "valid report has no issues", "ReleaseReport.Validate");

        MetricClaim[] flawed =
        [
            new("lead-time", 65, null, "commit merged", "prod deployed", SummaryStat.Median, SummaryStat.Median),
            new("change-fail-rate", 0.1, 20, "", "incident opened", SummaryStat.Mean, SummaryStat.Mean),
            new("recovery-time", 131, 5, "alert fired", "service restored", SummaryStat.Median, SummaryStat.Mean)
        ];

        var bad = ReleaseReport.Validate(flawed);
        Check.Equal(false, bad.IsValid, "flawed report is invalid", "ReleaseReport.Validate");
        Check.That(bad.Issues.Any(i => i.Contains("missing metric: deployment-frequency")), "reports missing metric: deployment-frequency", Check.Show(bad.Issues), "ReleaseReport.Validate");
        Check.That(bad.Issues.Any(i => i.Contains("lead-time") && i.Contains("denominator")), "reports missing denominator on lead-time", Check.Show(bad.Issues), "ReleaseReport.Validate");
        Check.That(bad.Issues.Any(i => i.Contains("change-fail-rate") && i.Contains("clock")), "reports missing start/end clock on change-fail-rate", Check.Show(bad.Issues), "ReleaseReport.Validate");
        Check.That(bad.Issues.Any(i => i.Contains("recovery-time") && i.Contains("label mismatch")), "reports mixed mean/median label mismatch on recovery-time", Check.Show(bad.Issues), "ReleaseReport.Validate");
    }
}
