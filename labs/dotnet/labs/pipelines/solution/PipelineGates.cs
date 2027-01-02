using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

public enum TestRunnerKind
{
    VsTest,
    MicrosoftTestingPlatform,
}

public sealed record GateResult(bool Passed, string? FailureReason);

public sealed record PipelineStep(
    string Name,
    string Run,
    IReadOnlyDictionary<string, string>? Env = null,
    string? If = null,
    bool ContinueOnError = false,
    string? Uses = null,
    IReadOnlyDictionary<string, string>? With = null);

public sealed record TestDuration(string Name, double DurationMs);

public sealed record TestShard(int ShardIndex, IReadOnlyList<string> Tests, double TotalDurationMs);

public sealed record MatrixLane(string Os, string Browser, bool Required = true);

public sealed record MatrixReport(
    bool Passed,
    IReadOnlyList<string> BlockingLanes,
    IReadOnlyList<string> InformationalLanes,
    IReadOnlyList<string> Violations);

public sealed record SecretFinding(string StepName, string Kind, string Detail);

public sealed record PipelineJob(
    string Name,
    string Os,
    string SdkVersion,
    IReadOnlyList<PipelineStep> Steps,
    bool FailFast = true,
    IReadOnlyList<MatrixLane>? Matrix = null);

public sealed record WorkflowModel(string Name, IReadOnlyList<PipelineJob> Jobs);

public static class ZeroTestGate
{
    public static GateResult Evaluate(TestRunnerKind runner, int exitCode, int testsExecuted, string commandLine)
    {
        // lab:begin Step 1: enforce zero-test failure semantics for VSTest and Microsoft.Testing.Platform.
        if (runner == TestRunnerKind.MicrosoftTestingPlatform)
        {
            if (exitCode == 8)
                return new GateResult(false, "Microsoft.Testing.Platform exited with code 8 (zero tests executed).");
            if (exitCode != 0)
                return new GateResult(false, $"Microsoft.Testing.Platform exited with code {exitCode}.");
            if (testsExecuted <= 0)
                return new GateResult(false, "Zero tests executed.");
            if (!commandLine.Contains("--report-trx", StringComparison.OrdinalIgnoreCase))
                return new GateResult(false, "Microsoft.Testing.Platform command line is missing --report-trx.");
            return new GateResult(true, null);
        }

        // VSTest
        if (exitCode != 0)
            return new GateResult(false, $"VSTest exited with code {exitCode}.");
        if (testsExecuted <= 0)
            return new GateResult(false, "VSTest exit 0 trap: zero tests executed.");
        if (!commandLine.Contains("TreatNoTestsAsError", StringComparison.OrdinalIgnoreCase))
            return new GateResult(false, "VSTest command line is missing TreatNoTestsAsError to prevent exit 0 traps.");
        return new GateResult(true, null);
        // lab:end
    }
}

public static class ArtifactGate
{
    private static readonly string[] TestArtifactTokens = ["trx", "trace", "test-result", "playwright", "results"];

    public static IReadOnlyList<string> Validate(IReadOnlyList<PipelineStep> steps)
    {
        // lab:begin Step 2: require if: always() on test artifact upload steps so evidence survives failures.
        var violations = new List<string>();
        foreach (var step in steps)
        {
            var isUpload = step.Uses?.StartsWith("actions/upload-artifact", StringComparison.OrdinalIgnoreCase) == true;
            if (!isUpload) continue;

            var meta = $"{step.Name} {(step.With is not null ? string.Join(" ", step.With.Values) : "")}";
            var isTestArtifact = TestArtifactTokens.Any(t => meta.Contains(t, StringComparison.OrdinalIgnoreCase));
            if (!isTestArtifact) continue;

            var condition = (step.If ?? "").Trim();
            if (!string.Equals(condition, "always()", StringComparison.OrdinalIgnoreCase))
                violations.Add($"Step '{step.Name}' uploads test artifacts without if: always() (found '{condition}').");
        }
        return violations;
        // lab:end
    }
}

public static class TestSharder
{
    public static IReadOnlyList<TestShard> Assign(IReadOnlyList<TestDuration> tests, int workerCount)
    {
        // lab:begin Step 3: greedily assign tests longest-first to the least-loaded worker, preserving every test exactly once.
        if (workerCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(workerCount), "workerCount must be at least 1.");

        var buckets = Enumerable.Range(0, workerCount)
            .Select(i => (Index: i, Tests: new List<string>(), Total: 0.0))
            .ToArray();

        var ordered = tests
            .OrderByDescending(t => t.DurationMs)
            .ThenBy(t => t.Name, StringComparer.Ordinal);

        foreach (var test in ordered)
        {
            var target = 0;
            for (var i = 1; i < buckets.Length; i++)
            {
                if (buckets[i].Total < buckets[target].Total)
                    target = i;
            }
            buckets[target].Tests.Add(test.Name);
            buckets[target] = (buckets[target].Index, buckets[target].Tests, buckets[target].Total + test.DurationMs);
        }

        return buckets
            .Select(b => new TestShard(b.Index, b.Tests.ToArray(), b.Total))
            .ToArray();
        // lab:end
    }
}

public static class MatrixGate
{
    public static MatrixReport Validate(PipelineJob job)
    {
        // lab:begin Step 4: require fail-fast: false on multi-lane matrices, reject duplicates, and distinguish blocking vs informational lanes.
        var lanes = job.Matrix ?? [];
        var blocking = new List<string>();
        var informational = new List<string>();
        var violations = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var lane in lanes)
        {
            var label = $"{lane.Os}/{lane.Browser}";
            if (!seen.Add(label))
                violations.Add($"Duplicate matrix lane '{label}' in job '{job.Name}'.");
            if (lane.Required)
                blocking.Add(label);
            else
                informational.Add(label);
        }

        if (lanes.Count > 1 && job.FailFast)
            violations.Add($"Job '{job.Name}' must set fail-fast: false so sibling matrix lanes finish collecting evidence.");
        if (lanes.Count > 0 && blocking.Count == 0)
            violations.Add($"Job '{job.Name}' matrix has no blocking (required) lanes.");

        return new MatrixReport(violations.Count == 0, blocking, informational, violations);
        // lab:end
    }
}

public static class SecretLeakScanner
{
    public static IReadOnlyList<SecretFinding> Scan(IReadOnlyList<PipelineStep> steps)
    {
        // lab:begin Step 5: detect unmasked secret/token echoing and unsafe environment dumps in pipeline run scripts.
        var findings = new List<SecretFinding>();
        foreach (var step in steps)
        {
            if (string.IsNullOrWhiteSpace(step.Run)) continue;
            foreach (var rawLine in step.Run.ReplaceLineEndings("\n").Split('\n'))
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith('#')) continue;

                if (EnvDumpRegex.IsMatch(line))
                    findings.Add(new SecretFinding(step.Name, "EnvDump", line));
                else if (SecretEchoRegex.IsMatch(line))
                    findings.Add(new SecretFinding(step.Name, "SecretEcho", line));
            }
        }
        return findings;
        // lab:end
    }

    private static readonly Regex EnvDumpRegex = new(@"^(?:env|printenv|set|export\s+-p|Get-ChildItem\s+Env:|dir\s+env:)\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex SecretEchoRegex = new(@"(?:echo|printf|Write-Host|Write-Output)\b.*(?:\$\{\{\s*secrets\.[^}]+\}\}|\$\{?[A-Za-z_]*(?:TOKEN|SECRET|PASSWORD|API_KEY|KEY)[A-Za-z0-9_]*\}?|\$env:[A-Za-z_]*(?:TOKEN|SECRET|PASSWORD|API_KEY|KEY)[A-Za-z0-9_]*)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}

public static class NuGetCacheKeyBuilder
{
    public static string Build(string os, string sdkVersion, string lockFileContent)
    {
        // lab:begin Step 6: build a deterministic lock-file-based cache key using normalized OS, major.minor SDK line, and SHA-256 hash of LF-normalized lock file content.
        if (string.IsNullOrWhiteSpace(os))
            throw new ArgumentException("OS must not be blank.", nameof(os));
        if (string.IsNullOrWhiteSpace(sdkVersion))
            throw new ArgumentException("SDK version must not be blank.", nameof(sdkVersion));
        if (string.IsNullOrWhiteSpace(lockFileContent))
            throw new ArgumentException("Lock file content must not be blank.", nameof(lockFileContent));

        var normalizedOs = os.Trim().ToLowerInvariant();
        var parts = sdkVersion.Trim().Split('.');
        var sdkLine = parts.Length >= 2 ? $"{parts[0]}.{parts[1]}" : parts[0];
        var normalizedLock = lockFileContent.Replace("\r\n", "\n").Replace("\r", "\n");
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalizedLock));
        var hash16 = Convert.ToHexStringLower(hashBytes)[..16];
        return $"nuget-{normalizedOs}-dotnet{sdkLine}-{hash16}";
        // lab:end
    }
}
