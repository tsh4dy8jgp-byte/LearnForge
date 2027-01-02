using Labs.Checks;

public static class Step1
{
    public static void Run()
    {
        var vsTrap = ZeroTestGate.Evaluate(TestRunnerKind.VsTest, exitCode: 0, testsExecuted: 0, commandLine: "dotnet test --settings run.runsettings -- RunConfiguration.TreatNoTestsAsError=true");
        Check.That(!vsTrap.Passed && vsTrap.FailureReason is not null && vsTrap.FailureReason.Contains("zero", StringComparison.OrdinalIgnoreCase), "VSTest exit 0 with 0 tests fails", Check.Show(vsTrap), "ZeroTestGate.Evaluate");

        var vsNoFlag = ZeroTestGate.Evaluate(TestRunnerKind.VsTest, exitCode: 0, testsExecuted: 5, commandLine: "dotnet test");
        Check.That(!vsNoFlag.Passed && vsNoFlag.FailureReason is not null && vsNoFlag.FailureReason.Contains("TreatNoTestsAsError", StringComparison.OrdinalIgnoreCase), "VSTest without TreatNoTestsAsError fails", Check.Show(vsNoFlag), "ZeroTestGate.Evaluate");

        var vsOk = ZeroTestGate.Evaluate(TestRunnerKind.VsTest, exitCode: 0, testsExecuted: 5, commandLine: "dotnet test -- RunConfiguration.TreatNoTestsAsError=true");
        Check.That(vsOk.Passed, "VSTest with tests and TreatNoTestsAsError passes", Check.Show(vsOk), "ZeroTestGate.Evaluate");

        var mtpZero = ZeroTestGate.Evaluate(TestRunnerKind.MicrosoftTestingPlatform, exitCode: 8, testsExecuted: 0, commandLine: "dotnet test --report-trx");
        Check.That(!mtpZero.Passed && mtpZero.FailureReason is not null && mtpZero.FailureReason.Contains('8') && mtpZero.FailureReason.Contains("zero", StringComparison.OrdinalIgnoreCase), "MTP exit code 8 fails mentioning code 8 and zero tests", Check.Show(mtpZero), "ZeroTestGate.Evaluate");

        var mtpNoTrx = ZeroTestGate.Evaluate(TestRunnerKind.MicrosoftTestingPlatform, exitCode: 0, testsExecuted: 10, commandLine: "dotnet test");
        Check.That(!mtpNoTrx.Passed && mtpNoTrx.FailureReason is not null && mtpNoTrx.FailureReason.Contains("--report-trx", StringComparison.OrdinalIgnoreCase), "MTP without --report-trx fails", Check.Show(mtpNoTrx), "ZeroTestGate.Evaluate");

        var mtpOk = ZeroTestGate.Evaluate(TestRunnerKind.MicrosoftTestingPlatform, exitCode: 0, testsExecuted: 10, commandLine: "dotnet test --report-trx");
        Check.That(mtpOk.Passed, "MTP with exit 0, tests > 0, and --report-trx passes", Check.Show(mtpOk), "ZeroTestGate.Evaluate");
    }
}

public static class Step2
{
    public static void Run()
    {
        var bad = new[]
        {
            new PipelineStep("Upload TRX", "", If: "success()", Uses: "actions/upload-artifact@v4", With: new Dictionary<string, string> { ["path"] = "TestResults/*.trx" }),
            new PipelineStep("Upload trace", "", If: null, Uses: "actions/upload-artifact@v4", With: new Dictionary<string, string> { ["name"] = "playwright-trace" }),
            new PipelineStep("Upload docs", "", If: "success()", Uses: "actions/upload-artifact@v4", With: new Dictionary<string, string> { ["name"] = "site-docs" }),
        };
        var violations = ArtifactGate.Validate(bad);
        Check.Equal(2, violations.Count, "flags both TRX and trace uploads missing if: always(), ignores docs", Check.Show(violations));

        var good = new[]
        {
            new PipelineStep("Upload TRX", "", If: "always()", Uses: "actions/upload-artifact@v4", With: new Dictionary<string, string> { ["path"] = "TestResults/*.trx" }),
        };
        Check.Sequence([], ArtifactGate.Validate(good), "if: always() passes artifact gate", "ArtifactGate.Validate");
    }
}

public static class Step3
{
    public static void Run()
    {
        var tests = new[]
        {
            new TestDuration("t1", 10),
            new TestDuration("t2", 50),
            new TestDuration("t3", 30),
            new TestDuration("t4", 40),
            new TestDuration("t5", 20),
        };
        var shards = TestSharder.Assign(tests, 2);
        Check.Equal(2, shards.Count, "two shards created", "TestSharder.Assign");
        var assigned = shards.SelectMany(s => s.Tests).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Check.Sequence(["t1", "t2", "t3", "t4", "t5"], assigned, "every test assigned exactly once", "TestSharder.Assign");
        var makespan = shards.Max(s => s.TotalDurationMs);
        Check.Equal(80.0, makespan, "greedy LPT makespan is 80ms", "TestSharder.Assign: sort descending");

        var sparse = TestSharder.Assign([new TestDuration("only", 12)], 3);
        Check.Equal(3, sparse.Count, "returns all workerCount shards even when tests < workers", "TestSharder.Assign");
        Check.Throws<ArgumentOutOfRangeException>(() => TestSharder.Assign(tests, 0), "workerCount <= 0 throws", "TestSharder.Assign");
    }
}

public static class Step4
{
    public static void Run()
    {
        var badJob = new PipelineJob("test", "ubuntu-latest", "10.0.105", [], FailFast: true, Matrix:
        [
            new MatrixLane("ubuntu-latest", "chromium", Required: true),
            new MatrixLane("windows-latest", "webkit", Required: false),
            new MatrixLane("ubuntu-latest", "chromium", Required: true),
        ]);
        var bad = MatrixGate.Validate(badJob);
        Check.That(!bad.Passed, "matrix with fail-fast: true and duplicate lane fails", Check.Show(bad), "MatrixGate.Validate");
        Check.That(bad.Violations.Any(v => v.Contains("fail-fast", StringComparison.OrdinalIgnoreCase)), "flags fail-fast: true", Check.Show(bad.Violations), "MatrixGate.Validate");
        Check.That(bad.Violations.Any(v => v.Contains("Duplicate", StringComparison.OrdinalIgnoreCase)), "flags duplicate lane", Check.Show(bad.Violations), "MatrixGate.Validate");

        var goodJob = badJob with
        {
            FailFast = false,
            Matrix =
            [
                new MatrixLane("ubuntu-latest", "chromium", Required: true),
                new MatrixLane("windows-latest", "webkit", Required: false),
            ],
        };
        var good = MatrixGate.Validate(goodJob);
        Check.That(good.Passed, "isolated matrix with blocking + informational lane passes", Check.Show(good), "MatrixGate.Validate");
        Check.Sequence(["ubuntu-latest/chromium"], good.BlockingLanes, "blocking lane separated", "MatrixGate.Validate");
        Check.Sequence(["windows-latest/webkit"], good.InformationalLanes, "informational lane separated", "MatrixGate.Validate");
    }
}

public static class Step5
{
    public static void Run()
    {
        var steps = new[]
        {
            new PipelineStep("Leak token", "echo ${{ secrets.NUGET_TOKEN }}"),
            new PipelineStep("Dump env", "# safe comment\nenv"),
            new PipelineStep("Echo var", "echo \"$API_KEY\""),
            new PipelineStep("Safe header", "curl -H \"Authorization: Bearer $API_TOKEN\" https://example.local"),
            new PipelineStep("Safe comment", "# echo $SECRET_TOKEN"),
        };
        var findings = SecretLeakScanner.Scan(steps);
        Check.Equal(3, findings.Count, "detects exact 3 unsafe lines", Check.Show(findings));
        Check.That(findings.Any(f => f.StepName == "Dump env" && f.Kind == "EnvDump"), "flags env dump", Check.Show(findings), "SecretLeakScanner.Scan");
        Check.That(findings.Any(f => f.StepName == "Leak token" && f.Kind == "SecretEcho"), "flags GitHub secret echo", Check.Show(findings), "SecretLeakScanner.Scan");
        Check.That(findings.Any(f => f.StepName == "Echo var" && f.Kind == "SecretEcho"), "flags API_KEY echo", Check.Show(findings), "SecretLeakScanner.Scan");
    }
}

public static class Step6
{
    public static void Run()
    {
        var lockLf = "{\n  \"version\": 2\n}";
        var lockCrlf = "{\r\n  \"version\": 2\r\n}";
        var k1 = NuGetCacheKeyBuilder.Build("Ubuntu-Latest", "10.0.101", lockLf);
        var k2 = NuGetCacheKeyBuilder.Build("ubuntu-latest", "10.0.199", lockCrlf);
        var kMinor = NuGetCacheKeyBuilder.Build("ubuntu-latest", "11.0.100", lockLf);
        var kOs = NuGetCacheKeyBuilder.Build("windows-latest", "10.0.101", lockLf);
        var kHash = NuGetCacheKeyBuilder.Build("ubuntu-latest", "10.0.101", "{\"version\":3}");

        Check.Equal(k1, k2, "patch bump, casing, and CRLF vs LF keep the same key", "NuGetCacheKeyBuilder.Build");
        Check.That(k1.StartsWith("nuget-ubuntu-latest-dotnet10.0-", StringComparison.Ordinal), "key includes normalized OS and major.minor SDK line", k1, "NuGetCacheKeyBuilder.Build");
        Check.That(k1 != kMinor, "minor/major SDK change invalidates key", $"{k1} == {kMinor}", "NuGetCacheKeyBuilder.Build");
        Check.That(k1 != kOs, "OS change invalidates key", $"{k1} == {kOs}", "NuGetCacheKeyBuilder.Build");
        Check.That(k1 != kHash, "lock file change invalidates key", $"{k1} == {kHash}", "NuGetCacheKeyBuilder.Build");
    }
}

public static class Step7
{
    public static void Run()
    {
        var broken = WorkflowYamlParser.Parse(WorkflowRepair.BrokenYaml);
        var before = WorkflowSafetyAudit.Run(broken, WorkflowRepair.SampleLockFile);
        Check.That(!before.Passed, "broken workflow fails audit", "passed unexpectedly", "WorkflowRepair.BrokenYaml");
        Check.That(before.ZeroTestViolations.Count > 0 && before.ArtifactViolations.Count > 0 && before.MatrixViolations.Count > 0 && before.SecretViolations.Count > 0 && before.CacheViolations.Count > 0,
            "broken workflow triggers all 5 safety gates", Check.Show(before), "WorkflowRepair.BrokenYaml");

        var fixedModel = WorkflowRepair.Repair(broken, WorkflowRepair.SampleLockFile);
        var after = WorkflowSafetyAudit.Run(fixedModel, WorkflowRepair.SampleLockFile);
        Check.That(after.Passed, "repaired workflow passes all 5 safety gates", Check.Show(after), "WorkflowRepair.Repair");
        Check.Equal(broken.Jobs.Count, fixedModel.Jobs.Count, "job count preserved", "WorkflowRepair.Repair");
        Check.Equal(broken.Jobs[0].Steps.Count, fixedModel.Jobs[0].Steps.Count, "step count preserved (do not delete steps)", "WorkflowRepair.Repair");
        Check.Equal(2, fixedModel.Jobs[0].Matrix?.Count ?? 0, "both blocking and informational matrix lanes preserved", "WorkflowRepair.Repair");
    }
}
