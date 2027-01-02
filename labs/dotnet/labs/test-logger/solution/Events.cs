public enum LogLevel { Debug, Info, Warning, Error }

/// <summary>One line of the log. Time is the time since the run started.</summary>
public sealed record LogEntry(TimeSpan Time, LogLevel Level, string Test, string Message);

/// <summary>A small test runner. It knows nothing about logging: it only raises events.</summary>
public sealed class MiniRunner(Func<TimeSpan> clock)
{
    public event Action<LogEntry>? Logged;
    public event Action<RunSummary>? RunFinished;

    /// <summary>
    /// Runs the tests in order. Each one logs "started" (Debug), then "passed" (Info) or "failed: MESSAGE" (Error).
    /// At the end it raises RunFinished.
    /// </summary>
    public void Run(params (string Name, Action Body)[] tests)
    {
        // lab:begin Step 1: raise Logged for every line. A test that fails must not end the run.
        // lab:give throw new NotImplementedException();
        var failed = new List<string>();
        foreach (var (name, body) in tests)
        {
            Raise(LogLevel.Debug, name, "started");
            try
            {
                body();
                Raise(LogLevel.Info, name, "passed");
            }
            catch (Exception error)
            {
                failed.Add(name);
                Raise(LogLevel.Error, name, "failed: " + error.Message);
            }
        }
        // lab:end
        // lab:begin Step 2: raise RunFinished with the numbers of this run.
        // lab:give
        RunFinished?.Invoke(new RunSummary(tests.Length, [.. failed], clock()));
        // lab:end
    }

    private void Raise(LogLevel level, string test, string message) => Logged?.Invoke(new LogEntry(clock(), level, test, message));
}

/// <summary>The result of a run. Nobody can change it afterwards, and equal results are equal.</summary>
public sealed record RunSummary(int Total, System.Collections.Immutable.ImmutableArray<string> Failed, TimeSpan Time)
{
    /// <summary>"3 tests, 1 failed (pay), 1.5 s" or "3 tests, 0 failed, 1.5 s".</summary>
    public override string ToString()
    {
        // lab:begin Step 2: the names of the failed tests stand in parentheses, separated by ", ".
        var names = Failed.IsEmpty ? "" : $" ({string.Join(", ", Failed)})";
        return $"{Total} tests, {Failed.Length} failed{names}, {Time.TotalSeconds:0.0} s";
        // lab:end
    }
}
