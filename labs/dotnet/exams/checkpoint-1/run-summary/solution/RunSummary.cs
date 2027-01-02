public enum Outcome { Passed, Failed, Skipped }

/// <summary>One line of a result file, such as "checkout;pays by card;failed;1250.5". The last part is the time in milliseconds.</summary>
public sealed record TestResult(string Suite, string Name, Outcome Outcome, double Milliseconds);

public static class RunSummary
{
    /// <summary>
    /// Reads one line. The outcome may be in any case. Programs write this file, so the number has a decimal point on every computer.
    /// A line that is not in this form is a FormatException. Its message contains the line, and its InnerException is the reason when there was another exception.
    /// </summary>
    public static TestResult Parse(string line)
    {
        // lab:begin Task 1, step 1
        try
        {
            if (line.Split(';') is [var suite, var name, var outcome, var time] && !int.TryParse(outcome, out _))
                return new(suite, name, Enum.Parse<Outcome>(outcome, ignoreCase: true), double.Parse(time, System.Globalization.CultureInfo.InvariantCulture));
        }
        catch (Exception error) when (error is ArgumentException or FormatException)
        {
            throw new FormatException($"Not a result: {line}", error);
        }
        throw new FormatException($"Not a result: {line}");
        // lab:end
    }

    /// <summary>The slowest test of each suite, without skipped tests. The suites are in alphabetical order.</summary>
    public static IReadOnlyList<(string Suite, string Name, double Milliseconds)> Slowest(IEnumerable<TestResult> results)
    {
        // lab:begin Task 1, step 2
        return results.Where(r => r.Outcome != Outcome.Skipped).GroupBy(r => r.Suite).OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => g.MaxBy(r => r.Milliseconds)!).Select(r => (r.Suite, r.Name, r.Milliseconds)).ToList();
        // lab:end
    }

    /// <summary>The tests that both passed and failed in these runs, as "suite/name", in alphabetical order.</summary>
    public static IReadOnlyList<string> Flaky(IEnumerable<IEnumerable<TestResult>> runs)
    {
        // lab:begin Task 1, step 3
        return runs.SelectMany(run => run).Where(r => r.Outcome != Outcome.Skipped).GroupBy(r => (r.Suite, r.Name))
            .Where(g => g.Select(r => r.Outcome).Distinct().Count() == 2)
            .Select(g => $"{g.Key.Suite}/{g.Key.Name}").Order(StringComparer.Ordinal).ToList();
        // lab:end
    }

    /// <summary>"3 tests, 1 failed, 2.5 s". Seconds have one decimal at most. Another program reads this line.</summary>
    public static string Line(IReadOnlyCollection<TestResult> results)
    {
        // lab:begin Task 1, step 4
        var seconds = results.Sum(r => r.Milliseconds) / 1000;
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{results.Count} tests, {results.Count(r => r.Outcome == Outcome.Failed)} failed, {seconds:0.#} s");
        // lab:end
    }
}
