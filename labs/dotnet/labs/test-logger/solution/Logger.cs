/// <summary>Where lines go: the console, a file, a list in a test.</summary>
public interface ILogSink
{
    void Write(string line);
}

/// <summary>Connects a runner with its sinks until it is disposed.</summary>
public sealed class TestLogger : IDisposable
{
    private readonly MiniRunner runner;
    private readonly IReadOnlyList<ILogSink> sinks;
    private readonly Func<LogEntry, string> format;
    private readonly Func<LogEntry, bool> filter;
    private readonly List<string> problems = [];

    /// <param name="format">Turns an entry into a line. The default is "00:01.250 INFO    login: passed".</param>
    /// <param name="filter">Says which entries are written. The default writes everything from Info on.</param>
    public TestLogger(MiniRunner runner, IEnumerable<ILogSink> sinks, Func<LogEntry, string>? format = null, Func<LogEntry, bool>? filter = null)
    {
        this.runner = runner;
        this.sinks = [.. sinks];
        this.format = format ?? Format;
        this.filter = filter ?? (entry => entry.Level >= LogLevel.Info);
        // lab:begin Step 4: subscribe to both events of the runner.
        // lab:give
        runner.Logged += OnLogged;
        runner.RunFinished += OnFinished;
        // lab:end
    }

    /// <summary>What went wrong in the sinks, as "TYPE: MESSAGE". A read-only view.</summary>
    public IReadOnlyList<string> Problems => problems.AsReadOnly();

    /// <summary>"00:01.250 INFO    login: passed": minutes, seconds and milliseconds, then the level in 7 columns.</summary>
    public static string Format(LogEntry entry)
    {
        // lab:begin Step 3: the format mm\:ss\.fff writes a TimeSpan like this.
        return $@"{entry.Time:mm\:ss\.fff} {entry.Level.ToString().ToUpperInvariant(),-7} {entry.Test}: {entry.Message}";
        // lab:end
    }

    // lab:begin Step 4: write the handlers. An entry passes the filter and the format. The summary is always written, as its ToString.
    // lab:give
    private void OnLogged(LogEntry entry)
    {
        if (filter(entry)) WriteAll(format(entry));
    }

    private void OnFinished(RunSummary summary) => WriteAll(summary.ToString());
    // lab:end

    /// <summary>Writes one line to every sink. A sink that throws is noted in Problems and does not stop the others.</summary>
    private void WriteAll(string line)
    {
        // lab:begin Steps 4 and 5: every sink gets the line, also when one before it throws.
        foreach (var sink in sinks)
        {
            try { sink.Write(line); }
            catch (Exception error) { problems.Add($"{error.GetType().Name}: {error.Message}"); }
        }
        // lab:end
    }

    /// <summary>Stops listening, and disposes every sink that can be disposed.</summary>
    public void Dispose()
    {
        // lab:begin Step 6: a second Dispose must do no harm.
        runner.Logged -= OnLogged;
        runner.RunFinished -= OnFinished;
        foreach (var sink in sinks) (sink as IDisposable)?.Dispose();
        // lab:end
    }
}

/// <summary>Writes lines to a file. Others may read the file during the run.</summary>
public sealed class FileSink : ILogSink, IDisposable
{
    // lab:begin Step 6: keep a StreamWriter open. Every line must be on the disk when Write returns.
    // lab:give public FileSink(string path)
    // lab:give {
    // lab:give     throw new NotImplementedException();
    // lab:give }
    // lab:give
    // lab:give public void Write(string line)
    // lab:give {
    // lab:give     throw new NotImplementedException();
    // lab:give }
    // lab:give
    // lab:give public void Dispose()
    // lab:give {
    // lab:give     throw new NotImplementedException();
    // lab:give }
    private readonly StreamWriter writer;

    public FileSink(string path) =>
        writer = new StreamWriter(new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read)) { AutoFlush = true, NewLine = "\n" };

    public void Write(string line) => writer.WriteLine(line);

    public void Dispose() => writer.Dispose();
    // lab:end
}
