using Labs.Checks;

public sealed class ListSink : ILogSink, IDisposable
{
    public List<string> Lines { get; } = [];
    public int Disposed { get; private set; }
    public void Write(string line) => Lines.Add(line);
    public void Dispose() => Disposed++;
}

public sealed class BrokenSink : ILogSink
{
    public void Write(string line) => throw new IOException("disk full");
}

public static class Sample
{
    /// <summary>A clock that moves by a quarter of a second each time somebody looks.</summary>
    public static MiniRunner Runner()
    {
        var time = TimeSpan.Zero;
        return new MiniRunner(() => time += TimeSpan.FromMilliseconds(250));
    }

    public static void Three(MiniRunner runner) => runner.Run(("login", () => { }), ("pay", () => throw new TimeoutException("no answer")), ("logout", () => { }));
}

public static class Step1
{
    public static void Run()
    {
        var runner = Sample.Runner();
        Sample.Three(runner);
        var entries = new List<LogEntry>();
        runner.Logged += entries.Add;
        Sample.Three(runner);
        Check.Sequence(["login started", "login passed", "pay started", "pay failed: no answer", "logout started", "logout passed"],
            entries.Select(e => $"{e.Test} {e.Message}"), "the entries of three tests, where pay fails", "Run: what happens after a failure?");
        Check.Sequence([LogLevel.Debug, LogLevel.Info, LogLevel.Debug, LogLevel.Error, LogLevel.Debug, LogLevel.Info], entries.Select(e => e.Level), "their levels", "Run: the level of each line");
    }
}

public static class Step2
{
    public static void Run()
    {
        var runner = Sample.Runner();
        RunSummary? summary = null;
        runner.RunFinished += s => summary = s;
        Sample.Three(runner);
        Check.That(summary is not null, "RunFinished is raised", "it is not", "Run: after the last test");
        Check.Equal((3, "pay"), (summary!.Total, string.Join(",", summary.Failed)), "the number of tests and the failed ones", "Run: the summary");
        Check.Equal("3 tests, 1 failed (pay), 1.5 s", new RunSummary(3, ["pay"], TimeSpan.FromSeconds(1.5)).ToString(), "the text with a failure", "RunSummary.ToString");
        Check.Equal("2 tests, 2 failed (a, b), 61.0 s", new RunSummary(2, ["a", "b"], TimeSpan.FromSeconds(61)).ToString(), "the text with two failures", "RunSummary.ToString: seconds of the whole run");
        Check.Equal("3 tests, 0 failed, 0.3 s", new RunSummary(3, [], TimeSpan.FromMilliseconds(260)).ToString(), "the text without a failure", "RunSummary.ToString: no empty parentheses");
    }
}

public static class Step3
{
    public static void Run()
    {
        Check.Equal("00:01.250 INFO    login: passed", TestLogger.Format(new(TimeSpan.FromMilliseconds(1250), LogLevel.Info, "login", "passed")), "an entry as a line", "Format: the time, and a level of 7 columns");
        Check.Equal("12:00.005 WARNING pay: slow", TestLogger.Format(new(new TimeSpan(0, 0, 12, 0, 5), LogLevel.Warning, "pay", "slow")), "an entry after twelve minutes", "Format");
    }
}

public static class Step4
{
    public static void Run()
    {
        var (runner, sink, second) = (Sample.Runner(), new ListSink(), new ListSink());
        using var logger = new TestLogger(runner, [sink, second], e => $"{e.Test}: {e.Message}");
        Sample.Three(runner);
        Check.Equal(4, sink.Lines.Count, "the number of lines: three results from Info on, and the summary", "OnLogged and OnFinished: the filter does not apply to the summary");
        Check.Sequence(["login: passed", "pay: failed: no answer", "logout: passed"], sink.Lines.Take(3), "the lines of the entries", "OnLogged: use filter and format");
        Check.That(sink.Lines[3].StartsWith("3 tests, 1 failed (pay)"), "the summary as the last line", sink.Lines[3], "OnFinished");
        Check.Sequence(sink.Lines, second.Lines, "the lines of the second sink", "WriteAll: every sink");
        var errors = new ListSink();
        using var quiet = new TestLogger(runner, [errors], e => e.Test, e => e.Level == LogLevel.Error);
        Sample.Three(runner);
        Check.Equal("pay", errors.Lines[0], "the first line of a logger that writes only errors", "OnLogged: use filter and format");
    }
}

public static class Step5
{
    public static void Run()
    {
        var (runner, sink) = (Sample.Runner(), new ListSink());
        using var logger = new TestLogger(runner, [new BrokenSink(), sink]);
        runner.Run(("login", () => { }));
        Check.Equal(2, sink.Lines.Count, "the lines of a sink that stands behind a broken one", "WriteAll: one try for each sink");
        Check.Sequence(["IOException: disk full", "IOException: disk full"], logger.Problems, "the problems", "WriteAll: note the type and the message");
    }
}

public static class Step6
{
    public static void Run()
    {
        var (runner, sink) = (Sample.Runner(), new ListSink());
        var file = new FileSink("run.log");
        var logger = new TestLogger(runner, [sink, file], e => e.Test);
        runner.Run(("login", () => { }));
        string Read()
        {
            using var stream = new FileStream("run.log", FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return new StreamReader(stream).ReadToEnd().ReplaceLineEndings("\n");
        }
        Check.Equal("login\n1 tests, 0 failed, 0.8 s\n", Read(), "the file while it is still open", "FileSink.Write: a StreamWriter keeps lines in memory until it is flushed");
        logger.Dispose();
        Check.Equal(1, sink.Disposed, "how often the first sink was disposed", "Dispose: sinks that can be disposed");
        runner.Run(("late", () => { }));
        Check.Equal(2, sink.Lines.Count, "the number of lines after Dispose and another run", "Dispose: both events");
        File.Delete("run.log");
        logger.Dispose();
    }
}

public static class Step7
{
    public static void Run()
    {
        var target = new ListSink();
        var sink = new GroupingSink(target);
        sink.Write("a", "a1");
        sink.Write("b", "b1");
        sink.Write("a", "a2");
        Check.Equal(0, target.Lines.Count, "the number of lines passed on before a test is complete", "Write");
        sink.Complete("a");
        sink.Complete("unknown");
        Check.Sequence(["a1", "a2"], target.Lines, "the lines after test a is complete", "Complete: only the lines of this test");
        sink.Write("a", "a3");
        sink.Complete("a");
        Check.Sequence(["a1", "a2", "a3"], target.Lines, "the lines after test a ran again", "Complete: forget what was passed on");
        sink.Write("c", "c1");
        sink.Write("b", "b2");
        sink.Dispose();
        sink.Dispose();
        Check.Sequence(["(incomplete) b1", "(incomplete) b2", "(incomplete) c1"], target.Lines.Skip(3), "what Dispose passes on", "Dispose: test by test, in the order of the first line");
        Check.Throws<ObjectDisposedException>(() => sink.Write("d", "d1"), "Write after Dispose", "Write");

        var busy = new ListSink();
        using var parallel = new GroupingSink(busy);
        Parallel.For(0, 200, t =>
        {
            for (var i = 0; i < 20; i++) parallel.Write("t" + t, $"{t}");
            parallel.Complete("t" + t);
        });
        Check.Equal(4000, busy.Lines.Count, "the number of lines of 200 parallel tests with 20 lines each", "Write and Complete: several threads");
        var changes = busy.Lines.Zip(busy.Lines.Skip(1)).Count(p => p.First != p.Second);
        Check.Equal(199, changes, "how often the lines change from one test to another", "Complete: two tests can finish at the same moment");
    }
}

public static class Step8
{
    public static void Run()
    {
        int reads = 0;
        IEnumerable<LogEntry> Rows()
        {
            reads++;
            yield return new(TimeSpan.Zero, LogLevel.Warning, "tax", "late");
            foreach (var name in new[] { "pay", "Pay", "pay", "cart" })
                yield return new(TimeSpan.Zero, LogLevel.Error, name, "red");
        }
        string[] names = Memory.Failures(Rows());
        Check.Sequence(["pay", "Pay", "cart"], names, "first error per exact name", "Failures: preserve order and case");
        Check.Equal(1, reads, "enumerations of a log", "Failures: read once");
        Check.Sequence(Array.Empty<string>(), Memory.Failures([]), "a clean run", "Failures");
    }
}
