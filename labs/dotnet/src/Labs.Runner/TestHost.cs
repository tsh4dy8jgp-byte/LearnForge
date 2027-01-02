using System.Reflection;
using Labs.Checks;
using NUnit.Framework.Api;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

namespace Labs.Runner;

/// <summary>Runs the learner's tests inside this process, without a test adapter. Both NUnit and xUnit tests work.</summary>
internal static class TestHost
{
    public static async Task<StepReport> Run(Assembly assembly)
    {
        var xunit = await XunitSuite.Run(assembly);
        if (xunit.Any(r => r.Outcome != TestOutcome.Skipped))
            return xunit.FirstOrDefault(r => r.Outcome == TestOutcome.Failed) is { } broken
                ? new(StepOutcome.Missed, "every test passes", $"{broken.Name} failed: {broken.Message?.Trim()}", broken.Name, TestFailed: true)
                : new(StepOutcome.Passed, Actual: $"{xunit.Count(r => r.Outcome == TestOutcome.Passed)} tests passed");

        var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
        runner.Load(assembly, new Dictionary<string, object> { ["NumberOfTestWorkers"] = 0 });
        var result = runner.Run(TestListener.NULL, TestFilter.Empty);
        if (result.PassCount + result.FailCount == 0)
        {
            var reason = result.SkipCount + result.InconclusiveCount > 0 ? "every test was skipped or inconclusive" : result.Message is { Length: > 0 } message ? message : "no test was found";
            return new(StepOutcome.Todo, Actual: reason);
        }
        if (result.FailCount == 0 && result.ResultState.Status != TestStatus.Failed) return new(StepOutcome.Passed, Actual: $"{result.PassCount} tests passed");
        var failed = Leaves(result).FirstOrDefault(r => r.ResultState.Status == TestStatus.Failed) ?? result;
        return new(StepOutcome.Missed, "every test passes", $"{failed.Name} failed: {failed.Message?.Trim()}", failed.Name, TestFailed: true);
    }

    private static IEnumerable<ITestResult> Leaves(ITestResult result) =>
        result.HasChildren ? result.Children.SelectMany(Leaves) : [result];
}
