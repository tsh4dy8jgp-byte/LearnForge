public sealed record WorkflowAuditReport(
    bool Passed,
    IReadOnlyList<string> ZeroTestViolations,
    IReadOnlyList<string> ArtifactViolations,
    IReadOnlyList<string> MatrixViolations,
    IReadOnlyList<string> SecretViolations,
    IReadOnlyList<string> CacheViolations);

public static class WorkflowYamlParser
{
    public static WorkflowModel Parse(string yaml)
    {
        var workflowName = "ci";
        var jobs = new List<PipelineJob>();
        var currentJobName = "";
        var os = "ubuntu-latest";
        var sdk = "10.0.100";
        var failFast = true;
        var matrix = new List<MatrixLane>();
        var steps = new List<PipelineStep>();
        var inMatrix = false;

        string? stepName = null, stepRun = null, stepIf = null, stepUses = null;
        Dictionary<string, string>? stepWith = null;
        var inWith = false;

        void FlushStep()
        {
            if (stepName is not null)
                steps.Add(new PipelineStep(stepName, stepRun ?? "", If: stepIf, Uses: stepUses, With: stepWith));
            stepName = stepRun = stepIf = stepUses = null;
            stepWith = null;
            inWith = false;
        }

        void FlushJob()
        {
            FlushStep();
            if (currentJobName.Length > 0)
                jobs.Add(new PipelineJob(currentJobName, os, sdk, steps.ToArray(), failFast, matrix.ToArray()));
            currentJobName = "";
            os = "ubuntu-latest";
            sdk = "10.0.100";
            failFast = true;
            matrix = [];
            steps = [];
            inMatrix = false;
        }

        foreach (var raw in yaml.ReplaceLineEndings("\n").Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.TrimStart().StartsWith('#')) continue;
            var indent = raw.Length - raw.TrimStart().Length;
            var line = raw.Trim();

            if (indent == 0 && line.StartsWith("name:", StringComparison.Ordinal))
                workflowName = line["name:".Length..].Trim();
            else if (indent == 2 && line.EndsWith(':') && line != "steps:")
            {
                FlushJob();
                currentJobName = line[..^1].Trim();
            }
            else if (line.StartsWith("runs-on:", StringComparison.Ordinal))
                os = line["runs-on:".Length..].Trim();
            else if (line.StartsWith("sdk:", StringComparison.Ordinal))
                sdk = line["sdk:".Length..].Trim();
            else if (line.StartsWith("fail-fast:", StringComparison.Ordinal))
                failFast = string.Equals(line["fail-fast:".Length..].Trim(), "true", StringComparison.OrdinalIgnoreCase);
            else if (line == "matrix:")
                inMatrix = true;
            else if (line == "steps:")
                inMatrix = false;
            else if (inMatrix && line.StartsWith("- ", StringComparison.Ordinal))
            {
                var fields = line[2..].Split(',', StringSplitOptions.TrimEntries);
                var laneOs = "ubuntu-latest";
                var browser = "chromium";
                var required = true;
                foreach (var f in fields)
                {
                    var kv = f.Split('=', 2, StringSplitOptions.TrimEntries);
                    if (kv.Length != 2) continue;
                    if (kv[0] == "os") laneOs = kv[1];
                    else if (kv[0] == "browser") browser = kv[1];
                    else if (kv[0] == "required") required = bool.Parse(kv[1]);
                }
                matrix.Add(new MatrixLane(laneOs, browser, required));
            }
            else if (!inMatrix && line.StartsWith("- name:", StringComparison.Ordinal))
            {
                FlushStep();
                stepName = line["- name:".Length..].Trim();
            }
            else if (line.StartsWith("run:", StringComparison.Ordinal))
            {
                inWith = false;
                stepRun = line["run:".Length..].Trim();
            }
            else if (line.StartsWith("if:", StringComparison.Ordinal))
            {
                inWith = false;
                stepIf = line["if:".Length..].Trim();
            }
            else if (line.StartsWith("uses:", StringComparison.Ordinal))
            {
                inWith = false;
                stepUses = line["uses:".Length..].Trim();
            }
            else if (line == "with:")
            {
                inWith = true;
                stepWith = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }
            else if (inWith && stepWith is not null && line.Contains(':'))
            {
                var kv = line.Split(':', 2, StringSplitOptions.TrimEntries);
                stepWith[kv[0]] = kv[1];
            }
        }
        FlushJob();
        return new WorkflowModel(workflowName, jobs);
    }
}

public static class WorkflowSafetyAudit
{
    public static WorkflowAuditReport Run(WorkflowModel workflow, string lockFileContent)
    {
        var zero = new List<string>();
        var artifacts = new List<string>();
        var matrix = new List<string>();
        var secrets = new List<string>();
        var cache = new List<string>();

        foreach (var job in workflow.Jobs)
        {
            foreach (var step in job.Steps)
            {
                if (step.Run.Contains("dotnet test", StringComparison.OrdinalIgnoreCase))
                {
                    var result = ZeroTestGate.Evaluate(TestRunnerKind.MicrosoftTestingPlatform, exitCode: 0, testsExecuted: 12, commandLine: step.Run);
                    if (!result.Passed) zero.Add($"{job.Name}/{step.Name}: {result.FailureReason}");
                }
                if (step.Uses?.StartsWith("actions/cache", StringComparison.OrdinalIgnoreCase) == true)
                {
                    var expectedKey = NuGetCacheKeyBuilder.Build(job.Os, job.SdkVersion, lockFileContent);
                    var actualKey = step.With is not null && step.With.TryGetValue("key", out var k) ? k : "";
                    if (!string.Equals(actualKey, expectedKey, StringComparison.Ordinal))
                        cache.Add($"{job.Name}/{step.Name}: expected cache key '{expectedKey}' but found '{actualKey}'.");
                }
            }
            artifacts.AddRange(ArtifactGate.Validate(job.Steps));
            matrix.AddRange(MatrixGate.Validate(job).Violations);
            secrets.AddRange(SecretLeakScanner.Scan(job.Steps).Select(f => $"{job.Name}/{f.StepName}: {f.Kind} ({f.Detail})"));
        }

        var passed = zero.Count == 0 && artifacts.Count == 0 && matrix.Count == 0 && secrets.Count == 0 && cache.Count == 0;
        return new WorkflowAuditReport(passed, zero, artifacts, matrix, secrets, cache);
    }
}

public static class WorkflowRepair
{
    public const string SampleLockFile = "{\"version\":2,\"dependencies\":{\"net10.0\":{\"NUnit\":\"5.1.0\"}}}";

    public const string BrokenYaml = """
        name: dotnet-ci
        jobs:
          test:
            runs-on: ubuntu-latest
            sdk: 10.0.105
            fail-fast: true
            matrix:
              - os=ubuntu-latest, browser=chromium, required=true
              - os=windows-latest, browser=webkit, required=false
            steps:
              - name: Restore cache
                uses: actions/cache@v4
                with:
                  path: ~/.nuget/packages
                  key: nuget-latest
              - name: Debug env
                run: env
              - name: Run tests
                run: dotnet test --no-build
              - name: Upload test results
                uses: actions/upload-artifact@v4
                if: success()
                with:
                  name: trx-results
                  path: TestResults/*.trx
        """;

    public static WorkflowModel Repair(WorkflowModel broken, string lockFileContent)
    {
        // lab:begin Step 7 (challenge): repair all 5 CI faults without deleting steps or matrix lanes.
        var repairedJobs = new List<PipelineJob>();
        foreach (var job in broken.Jobs)
        {
            var fixedFailFast = (job.Matrix?.Count ?? 0) > 1 ? false : job.FailFast;
            var fixedSteps = new List<PipelineStep>();
            foreach (var step in job.Steps)
            {
                var updated = step;

                if (updated.Uses?.StartsWith("actions/cache", StringComparison.OrdinalIgnoreCase) == true)
                {
                    var newWith = new Dictionary<string, string>(updated.With ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase)
                    {
                        ["key"] = NuGetCacheKeyBuilder.Build(job.Os, job.SdkVersion, lockFileContent),
                    };
                    updated = updated with { With = newWith };
                }

                if (SecretLeakScanner.Scan([updated]).Count > 0)
                    updated = updated with { Run = "echo \"environment check skipped (secrets masked)\"" };

                if (updated.Run.Contains("dotnet test", StringComparison.OrdinalIgnoreCase) &&
                    !updated.Run.Contains("--report-trx", StringComparison.OrdinalIgnoreCase))
                {
                    updated = updated with { Run = $"{updated.Run} --report-trx" };
                }

                if (updated.Uses?.StartsWith("actions/upload-artifact", StringComparison.OrdinalIgnoreCase) == true &&
                    ArtifactGate.Validate([updated]).Count > 0)
                {
                    updated = updated with { If = "always()" };
                }

                fixedSteps.Add(updated);
            }
            repairedJobs.Add(job with { FailFast = fixedFailFast, Steps = fixedSteps });
        }
        return broken with { Jobs = repairedJobs };
        // lab:end
    }
}
