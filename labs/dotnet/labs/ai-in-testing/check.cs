using System.Text.Json;
using Labs.Checks;
using Check = Labs.Checks.Check;

public static class Step1
{
    public static void Run()
    {
        var cases = SpecInputs.Derive();
        Check.That(cases.Length >= 7, "at least 7 equivalence/boundary cases", $"{cases.Length}", "SpecInputs.Derive");
        Check.That(cases.Any(c => c.OrderTotalCents < 0 && c.ExpectError), "an invalid negative total with ExpectError = true", "none found", "SpecInputs.Derive");
        foreach (var boundary in new[] { 0, 4_999, 5_000, 14_999, 15_000 })
            Check.That(cases.Any(c => c.OrderTotalCents == boundary && !c.ExpectError), $"a boundary case for total {boundary}", "missing", "SpecInputs.Derive");
        Check.That(cases.Any(c => c.Express && !c.ExpectError), "an express shipping case", "missing", "SpecInputs.Derive");
        Check.That(cases.Any(c => c.Hazardous && !c.ExpectError), "a hazardous cargo case", "missing", "SpecInputs.Derive");

        foreach (var c in cases.Where(x => !x.ExpectError))
        {
            var expected = Spec(new(c.OrderTotalCents, c.Express, c.Hazardous));
            Check.Equal(expected, c.ExpectedCents, $"expected fee for ({c.OrderTotalCents}, express={c.Express}, hazard={c.Hazardous})", "spec/ShippingRule.txt");
        }
    }

    private static int Spec(ShippingRequest r)
    {
        var baseFee = r.OrderTotalCents < 5_000 ? 900 : r.OrderTotalCents < 15_000 ? 450 : 0;
        return baseFee + (r.Express ? 600 : 0) + (r.Hazardous ? 1_200 : 0);
    }
}

public static class Step2
{
    public static void Run()
    {
        var allowed = new HashSet<string>(StringComparer.Ordinal) { "Quote", "That", "EqualTo", "Throws" };
        var snippet = """
            // Ignore comment: client.FakeInComment()
            /* Ignore block: client.FakeInBlock() */
            var label = "client.FakeInString()";
            var fee = client.Quote(5000, false, false);
            var bad = client.CalculateMagicDiscount(5000);
            var worse = client.ApplyLoyaltyBonus(5000);
            Assert.That(fee, Is.EqualTo(450));
            """;

        var unknown = ApiGuard.FindUnknownCalls(snippet, allowed);
        Check.That(!unknown.Contains("FakeInString"), "string literal ignored", "string literal flagged as a call", "ApiGuard.FindUnknownCalls");
        Check.That(!unknown.Contains("FakeInComment") && !unknown.Contains("FakeInBlock"), "comments ignored", "comment flagged as a call", "ApiGuard.FindUnknownCalls");
        Check.Sequence(["ApplyLoyaltyBonus", "CalculateMagicDiscount"], unknown, "hallucinated calls sorted ascending", "ApiGuard.FindUnknownCalls");
    }
}

public static class Step3
{
    public static void Run()
    {
        var buggy = new HashSet<int> { 999 };

        var self = AssertionAudit.Inspect("var actual = f(1); Assert.That(actual, Is.EqualTo(actual));", buggy);
        Check.That(self.Any(i => i.Kind == AssertionIssueKind.SelfComparison), "SelfComparison detected", "SelfComparison missed", "AssertionAudit.Inspect");

        var pass = AssertionAudit.Inspect("f(1); Assert.Pass(\"looks fine\");", buggy);
        Check.That(pass.Any(i => i.Kind == AssertionIssueKind.AlwaysPass), "AlwaysPass detected", "AlwaysPass missed", "AssertionAudit.Inspect");

        var missing = AssertionAudit.Inspect("var x = f(1); Console.WriteLine(x);", buggy);
        Check.That(missing.Any(i => i.Kind == AssertionIssueKind.MissingAssertion), "MissingAssertion detected", "MissingAssertion missed", "AssertionAudit.Inspect");

        var copied = AssertionAudit.Inspect("var x = f(15000); Assert.That(x, Is.EqualTo(999));", buggy);
        Check.That(copied.Any(i => i.Kind == AssertionIssueKind.CopiedBuggyConstant), "CopiedBuggyConstant detected", "CopiedBuggyConstant missed", "AssertionAudit.Inspect");

        var clean = AssertionAudit.Inspect("var x = f(5000); Assert.That(x, Is.EqualTo(450));", buggy);
        Check.Equal(0, clean.Length, "no issues for a valid assertion", "AssertionAudit.Inspect");
    }
}

public static class Step4
{
    public static void Run()
    {
        static int Spec(ShippingRequest r)
        {
            if (r.OrderTotalCents < 0) throw new ArgumentOutOfRangeException(nameof(r));
            var baseFee = r.OrderTotalCents < 5_000 ? 900 : r.OrderTotalCents < 15_000 ? 450 : 0;
            return baseFee + (r.Express ? 600 : 0) + (r.Hazardous ? 1_200 : 0);
        }

        var mutants = new Dictionary<string, Func<ShippingRequest, int>>
        {
            ["m1-5000-boundary"] = r => r.OrderTotalCents <= 5_000 ? 900 : r.OrderTotalCents < 15_000 ? 450 : 0,
            ["m2-15000-boundary"] = r => r.OrderTotalCents < 5_000 ? 900 : r.OrderTotalCents <= 15_000 ? 450 : 0,
            ["m3-free-express"] = r => r.OrderTotalCents >= 15_000 ? 0 : Spec(r),
            ["m4-negative-allowed"] = r => r.OrderTotalCents < 0 ? 900 : Spec(r),
            ["m5-no-hazard-stack"] = r => r.Express && r.Hazardous ? 1_200 + (r.OrderTotalCents < 5_000 ? 900 : r.OrderTotalCents < 15_000 ? 450 : 0) : Spec(r)
        };

        void Eq(int a, int b) { if (a != b) throw new InvalidOperationException($"{a} != {b}"); }
        var tests = new Dictionary<string, Action<Func<ShippingRequest, int>>>
        {
            ["at-5000"] = f => Eq(450, f(new(5_000, false, false))),
            ["at-15000"] = f => Eq(0, f(new(15_000, false, false))),
            ["express-at-15000"] = f => Eq(600, f(new(15_000, true, false))),
            ["mid-order-idle"] = f => Eq(450, f(new(8_000, false, false)))
        };

        var score = MutantHarness.Run(Spec, mutants, tests);
        Check.Sequence(["m1-5000-boundary", "m2-15000-boundary", "m3-free-express"], score.Killed, "killed mutants", "MutantHarness.Run");
        Check.Sequence(["m4-negative-allowed", "m5-no-hazard-stack"], score.Survivors, "surviving mutants", "MutantHarness.Run");
        Check.Sequence(["mid-order-idle"], score.IdleTests, "idle tests that kill zero mutants", "MutantHarness.Run");

        tests["broken-on-spec"] = f => Eq(999, f(new(5_000, false, false)));
        var err = Check.Throws<InvalidOperationException>(() => MutantHarness.Run(Spec, mutants, tests), "test red on spec throws InvalidOperationException", "MutantHarness.Run");
        Check.That(err.Message.Contains("broken-on-spec"), "error message names failing test on spec", err.Message, "MutantHarness.Run");
    }
}

public static class Step5
{
    public static void Run()
    {
        var diffWeak = """
            --- a/ShippingTests.cs
            +++ b/ShippingTests.cs
            @@ -10,3 +10,3 @@
            -Assert.That(fee, Is.EqualTo(450));
            +Assert.That(fee, Is.GreaterThan(0));
            """;
        var f1 = DiffGuard.FindWeakenedAssertions(diffWeak);
        Check.Equal(1, f1.Length, "weakened matcher detected", "DiffGuard.FindWeakenedAssertions");

        var diffDeleted = """
            --- a/ShippingTests.cs
            +++ b/ShippingTests.cs
            -Assert.That(fee, Is.EqualTo(0));
            """;
        var f2 = DiffGuard.FindWeakenedAssertions(diffDeleted);
        Check.Equal(1, f2.Length, "deleted assertion detected", "DiffGuard.FindWeakenedAssertions");

        var diffPass = """
            --- a/ShippingTests.cs
            +++ b/ShippingTests.cs
            -Assert.That(fee, Is.EqualTo(600));
            +Assert.Pass("ok");
            """;
        var f3 = DiffGuard.FindWeakenedAssertions(diffPass);
        Check.Equal(1, f3.Length, "Assert.Pass replacement detected", "DiffGuard.FindWeakenedAssertions");

        var diffFine = """
            --- a/ShippingTests.cs
            +++ b/ShippingTests.cs
            -Assert.That(fee, Is.EqualTo(451));
            +Assert.That(fee, Is.EqualTo(450));
            """;
        Check.Equal(0, DiffGuard.FindWeakenedAssertions(diffFine).Length, "no warning when keeping exact Is.EqualTo", "DiffGuard.FindWeakenedAssertions");
    }
}

public static class Step6
{
    public static void Run()
    {
        ModelRun[] runs =
        [
            new("p-lucky", 1, true),
            new("p-lucky", 2, false),
            new("p-lucky", 3, false),
            new("p-lucky", 4, false),
            new("p-lucky", 5, false),
            new("p-stable", 1, true),
            new("p-stable", 2, true),
            new("p-stable", 3, true),
            new("p-stable", 4, true),
            new("p-stable", 5, false),
            new("p-clean", 1, true),
            new("p-clean", 2, true)
        ];

        var scores = RunEvaluator.Score(runs, 0.80);
        Check.Sequence(["p-clean", "p-lucky", "p-stable"], scores.Select(s => s.PromptId), "prompt IDs ordered ascending", "RunEvaluator.Score");

        var lucky = scores.Single(s => s.PromptId == "p-lucky");
        Check.That(Math.Abs(lucky.PassRate - 0.20) < 0.0001, "pass rate for p-lucky is 0.20", $"{lucky.PassRate}", "RunEvaluator.Score");
        Check.Equal(false, lucky.MeetsThreshold, "1 lucky pass out of 5 does not meet 0.80 threshold", "RunEvaluator.Score");

        var stable = scores.Single(s => s.PromptId == "p-stable");
        Check.Equal(true, stable.MeetsThreshold, "4/5 (0.80) meets 0.80 threshold", "RunEvaluator.Score");
    }
}

public static class Step7
{
    public static void Run()
    {
        var json = File.ReadAllText(Path.Combine(Check.Work, "data", "ai-tests.json"));
        var candidates = JsonSerializer.Deserialize<AiTestCandidate[]>(json)!;
        Check.Equal(12, candidates.Length, "12 recorded AI test candidates", "data/ai-tests.json");

        var allowed = new HashSet<string>(StringComparer.Ordinal) { "Quote", "That", "EqualTo", "GreaterThan", "Pass" };
        var buggy = new HashSet<int> { 999 };
        var decisions = Triage.Classify(candidates, allowed, buggy);

        var expected = new[]
        {
            new TriageDecision("AI-01", Verdict.Keep, ReasonCode.Valid),
            new TriageDecision("AI-02", Verdict.Keep, ReasonCode.Valid),
            new TriageDecision("AI-03", Verdict.Strengthen, ReasonCode.BoundaryMissing),
            new TriageDecision("AI-04", Verdict.Strengthen, ReasonCode.WeakAssertion),
            new TriageDecision("AI-05", Verdict.Reject, ReasonCode.HallucinatedApi),
            new TriageDecision("AI-06", Verdict.Reject, ReasonCode.SelfComparison),
            new TriageDecision("AI-07", Verdict.Reject, ReasonCode.AlwaysPass),
            new TriageDecision("AI-08", Verdict.Reject, ReasonCode.MissingAssertion),
            new TriageDecision("AI-09", Verdict.Reject, ReasonCode.CopiedBuggyConstant),
            new TriageDecision("AI-10", Verdict.Reject, ReasonCode.WeakenedInDiff),
            new TriageDecision("AI-11", Verdict.Reject, ReasonCode.FlakyAcrossRuns),
            new TriageDecision("AI-12", Verdict.Keep, ReasonCode.Valid)
        };

        Check.Sequence(expected, decisions, "triage verdicts and reason codes for all 12 candidates", "Triage.Classify");
    }
}
