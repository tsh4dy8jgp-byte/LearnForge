using Labs.Checks;
using ProjectStories;

public static class Step1
{
    public static void Run()
    {
        StarStory[] stories =
        [
            new("flaky-suite", "CI failed often", "Cut flakes", "I replaced the static driver", "Green PRs", "14% -> 2% on 200 PR runs"),
            new("hard-bug", "Timeouts under load", "Find leak", "I isolated an unclosed connection", "Stable latency", "P95 1200ms -> 180ms"),
            new("technical-conflict", "Team wanted sleeps", "Win consensus", "I measured retry variance", "Adopted polling", "0 sleeps left"),
            new("coached-colleague", "New hire stuck", "Pair review", "I coached on test isolation", "Independent PRs", "3 merged solo"),
            new("decision-changed", "Planned full rewrite", "Ship faster", "I scoped contract checks", "Delivered early", "")
        ];

        Check.Sequence(["decision-changed"], Story.MissingSlots(stories), "slot with empty Metric is reported missing", "Story.MissingSlots");
        Check.Sequence(Story.CanonicalSlots, Story.MissingSlots([]), "empty list misses all 5 canonical slots", "Story.MissingSlots");
    }
}

public static class Step2
{
    public static void Run()
    {
        Check.Equal(ClaimKind.VagueSymptom, Story.ClassifyClaim("made it stable"), "vague symptom phrase 'made it stable'", "Story.ClassifyClaim");
        Check.Equal(ClaimKind.VagueSymptom, Story.ClassifyClaim("improved reliability across CI"), "vague claim without mechanism", "Story.ClassifyClaim");
        Check.Equal(ClaimKind.ConcreteMechanism, Story.ClassifyClaim("removed static driver shared across threads"), "concrete mechanism: static driver", "Story.ClassifyClaim");
        Check.Equal(ClaimKind.ConcreteMechanism, Story.ClassifyClaim("fixed shared DB user collisions"), "concrete mechanism: shared DB user", "Story.ClassifyClaim");
        Check.Equal(ClaimKind.ConcreteMechanism, Story.ClassifyClaim("added a missing await before asserting state"), "concrete mechanism: missing await", "Story.ClassifyClaim");
        Check.Equal(ClaimKind.ConcreteMechanism, Story.ClassifyClaim("made it stable after fixing the race condition"), "concrete mechanism wins even when outcome mentions stability", "Story.ClassifyClaim");
    }
}

public static class Step3
{
    public static void Run()
    {
        var weOnly = Story.CheckOwnership("We isolated the issue and fixed our pipeline.");
        Check.Equal(0, weOnly.ICount, "whole-word I/my/me count ignores 'i' inside 'isolated'", "Story.CheckOwnership");
        Check.Equal(2, weOnly.WeCount, "whole-word we/our/us count", "Story.CheckOwnership");
        Check.Equal(false, weOnly.HasPersonalDecision, "we-only story has no personal decision", "Story.CheckOwnership");

        var owned = Story.CheckOwnership("We saw flakes, so I replaced the static driver and measured 200 PR runs.");
        Check.Equal(1, owned.ICount, "first-person singular count", "Story.CheckOwnership");
        Check.Equal(1, owned.WeCount, "first-person plural count", "Story.CheckOwnership");
        Check.Equal(true, owned.HasPersonalDecision, "names own decision with I and action verb", "Story.CheckOwnership");

        var passive = Story.CheckOwnership("I attended the meeting with my team.");
        Check.Equal(false, passive.HasPersonalDecision, "first-person without decision verb is not a personal decision", "Story.CheckOwnership");
    }
}

public static class Step4
{
    public static void Run()
    {
        var ok = Evidence.CheckBeforeAfter(new("PR", 200, 14.0), new("PR", 200, 2.0));
        Check.Equal(true, ok.Comparable, "same environment and run count are comparable", "Evidence.CheckBeforeAfter");

        var missing = Evidence.CheckBeforeAfter(null, new("PR", 200, 2.0));
        Check.Equal(false, missing.Comparable, "missing baseline rejected", "Evidence.CheckBeforeAfter");
        Check.That(missing.Reason.Contains("baseline"), "reason mentions baseline", missing.Reason, "Evidence.CheckBeforeAfter");

        var envMismatch = Evidence.CheckBeforeAfter(new("staging", 200, 14.0), new("PR", 200, 2.0));
        Check.Equal(false, envMismatch.Comparable, "environment mismatch rejected (staging vs PR)", "Evidence.CheckBeforeAfter");
        Check.That(envMismatch.Reason.Contains("environment"), "reason mentions environment mismatch", envMismatch.Reason, "Evidence.CheckBeforeAfter");

        var baseline = new MetricSample("PR", 50, 14.0);
        Check.Equal(true, Evidence.CheckBeforeAfter(baseline, new("PR", 200, 2.0)).Comparable, "unequal valid samples", "Evidence.CheckBeforeAfter");
        foreach (var changed in new[] { baseline with { Population = "catalog" }, baseline with { Window = "monthly" }, baseline with { Runs = 0 } })
            Check.Equal(false, Evidence.CheckBeforeAfter(baseline, changed).Comparable, "invalid comparison", "Evidence.CheckBeforeAfter");
        var denomMismatch = Evidence.CheckBeforeAfter(baseline, baseline with { Policy = "after retries" });
        Check.Equal(false, denomMismatch.Comparable, "denominator mismatch rejected", "Evidence.CheckBeforeAfter");
        Check.That(denomMismatch.Reason.Contains("denominator"), "reason mentions denominator mismatch", denomMismatch.Reason, "Evidence.CheckBeforeAfter");
    }
}

public static class Step5
{
    public static void Run()
    {
        Check.Sequence([], Evidence.CheckDecision(new("per-test context", "static driver", "slower startup by 200ms")), "complete decision with rejected alternative and trade-off", "Evidence.CheckDecision");

        var same = Evidence.CheckDecision(new("Playwright", "playwright", "migration effort"));
        Check.That(same.Any(i => i.Contains("matches chosen")), "rejects rejected alternative equal to chosen approach", Check.Show(same), "Evidence.CheckDecision");

        var incomplete = Evidence.CheckDecision(new("per-test DB", "", null));
        Check.That(incomplete.Any(i => i.Contains("rejected alternative")), "reports missing rejected alternative", Check.Show(incomplete), "Evidence.CheckDecision");
        Check.That(incomplete.Any(i => i.Contains("trade-off")), "reports missing trade-off or price", Check.Show(incomplete), "Evidence.CheckDecision");
    }
}

public static class Step6
{
    public static void Run()
    {
        var cause = "shared static driver caused cross-test leaks";
        var action = "I replaced it with per-test contexts";
        var delta = "flakes dropped from 14% to 2% over 200 PR runs";
        var bloated = string.Join(" ", Enumerable.Repeat("context", 90)) + $" {cause}. {action}. {delta}.";

        var draft = new PitchDraft(bloated, cause, action, delta);
        var check30 = Pitch.CheckBudget(draft, thirtySecond: true);
        Check.Equal(false, check30.WithinBudget, "30-second pitch over 75 words is rejected", "Pitch.CheckBudget");
        Check.Sequence([], check30.MissingElements, "all three core elements present in bloated draft", "Pitch.CheckBudget");

        var check120 = Pitch.CheckBudget(draft, thirtySecond: false);
        Check.Equal(true, check120.WithinBudget, "same draft fits 2-minute (300-word) budget", "Pitch.CheckBudget");

        var compressed = Pitch.Compress(draft, Pitch.ThirtySecondBudget);
        Check.That(Pitch.CountWords(compressed) <= 75, "compressed pitch fits 75-word budget", $"{Pitch.CountWords(compressed)} words", "Pitch.Compress");
        Check.That(compressed.Contains(cause) && compressed.Contains(action) && compressed.Contains(delta), "compressed pitch preserves cause, own action, and measured delta", compressed, "Pitch.Compress");

        Check.Throws<ArgumentException>(() => Pitch.Compress(draft, 5), "impossible budget throws ArgumentException", "Pitch.Compress");
    }
}

public static class Step7
{
    public static void Run()
    {
        ProbeAnswer[] good =
        [
            new(ProbeKind.MissingMetricHonesty, "We did not measure rollback time before Q3, so I have no baseline to claim an exact reduction.", 30),
            new(ProbeKind.PersonalRoleScope, "I owned the test harness and built the per-test context factory while my colleague updated CI.", 30),
            new(ProbeKind.FailureLesson, "My first rollout broke nightly staging runs and delayed release by a day; since then I added canary gates.", 30)
        ];

        var passed = PanelDefense.AuditPanelAnswers(good);
        Check.Equal(true, passed.AllPassed, "all three honest, scoped, concise answers pass", "PanelDefense.AuditPanelAnswers");
        Check.Sequence([], passed.Issues, "no audit issues on valid panel answers", "PanelDefense.AuditPanelAnswers");

        ProbeAnswer[] flawed =
        [
            new(ProbeKind.MissingMetricHonesty, "It is guaranteed zero bugs now with exact savings.", 30),
            new(ProbeKind.PersonalRoleScope, "We fixed everything together on the team.", 30)
        ];

        var failed = PanelDefense.AuditPanelAnswers(flawed);
        Check.Equal(false, failed.AllPassed, "incomplete and evasive panel answers fail", "PanelDefense.AuditPanelAnswers");
        Check.That(failed.Issues.Any(i => i.Contains("missing probe: FailureLesson")), "reports missing FailureLesson probe", Check.Show(failed.Issues), "PanelDefense.AuditPanelAnswers");
        Check.That(failed.Issues.Any(i => i.Contains("fabricated certainty")), "flags fabricated certainty on missing metric", Check.Show(failed.Issues), "PanelDefense.AuditPanelAnswers");
        Check.That(failed.Issues.Any(i => i.Contains("PersonalRoleScope")), "flags missing personal role scope", Check.Show(failed.Issues), "PanelDefense.AuditPanelAnswers");
    }
}
