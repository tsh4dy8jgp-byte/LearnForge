/// <summary>
/// Worst(runs, count) returns at most count lines such as "pay: flaky on 2 of 4 commits".
/// - A test is flaky on a commit when it was green and red there. Ten runs on one commit still count as one commit.
/// - The second number is the number of commits on which this test ran.
/// - Most flaky commits first. Equal ones in the order of their names. Tests that were never flaky are not listed.
/// </summary>
public static class Weekly
{
    public static string[] Worst(IEnumerable<Run> runs, int count)
    {
        // lab:begin Challenge: fulfil the contract above.
        return [.. runs.GroupBy(r => r.Test).Select(test =>
            {
                var flaky = test.GroupBy(r => r.Commit).Count(c => c.Any(r => r.Passed) && c.Any(r => !r.Passed));
                return (Test: test.Key, Flaky: flaky, All: test.Select(r => r.Commit).Distinct().Count());
            })
            .Where(t => t.Flaky > 0).OrderByDescending(t => t.Flaky).ThenBy(t => t.Test, StringComparer.Ordinal).Take(count)
            .Select(t => $"{t.Test}: flaky on {t.Flaky} of {t.All} commits")];
        // lab:end
    }
}
