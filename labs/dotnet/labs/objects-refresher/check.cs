using Labs.Checks;

public static class Step1
{
    public static void Run()
    {
        Probe probe = new StatusProbe("shop", 204);
        Check.Equal("shop", probe.Name, "Name of the probe", "StatusProbe: pass the name to the base class");
        foreach (var (status, passes) in new[] { (200, true), (204, true), (299, true), (199, false), (300, false), (404, false) })
            Check.Equal(passes, new StatusProbe("x", status).Run(), $"Run for status {status}", "StatusProbe.Run: the limits");
    }
}

public static class Step2
{
    private sealed class Fixed(string name, bool passes) : Probe(name) { public override bool Run() => passes; }

    public static void Run()
    {
        object probe = new Fixed("database", true);
        Check.Equal("database: ok", probe.ToString(), "ToString through a variable of type object", "Probe.ToString: override replaces the method of the base class, new only hides it");
        Check.Equal("queue: failed", new Fixed("queue", false).ToString(), "ToString of a probe that fails", "Probe.ToString");
    }
}

public static class Step3
{
    public static void Run()
    {
        var memory = new MemoryReporter();
        IReporter reporter = memory;
        reporter.Report("a");
        reporter.Report("b");
        Check.Sequence(["a", "b"], memory.Lines, "Lines after two reports", "MemoryReporter.Report");
        Check.Equal(0, new MemoryReporter().Lines.Count, "the number of lines of a second reporter", "MemoryReporter: a static list is shared by all objects");
        var type = typeof(MemoryReporter).GetProperty("Lines")!.PropertyType;
        Check.That(!typeof(ICollection<string>).IsAssignableFrom(type), "a type for Lines that has no Add", type.Name, "MemoryReporter.Lines: the type of the property");
    }
}

public static class Step4
{
    public static void Run()
    {
        Check.Equal("450 ms", Durations.Format(TimeSpan.FromMilliseconds(450)), "Format of 450 milliseconds", "Durations.Format(TimeSpan)");
        Check.Equal("1.0 s", Durations.Format(TimeSpan.FromSeconds(1)), "Format of one second", "Durations.Format(TimeSpan): the boundary");
        Check.Equal("62.5 s", Durations.Format(TimeSpan.FromSeconds(62.5)), "Format of 62.5 seconds", "Durations.Format(TimeSpan): Seconds and TotalSeconds are different");
        Check.Equal("2.5 s", Durations.Format(2500), "Format(2500)", "Durations.Format(int)");
    }
}

public static class Step5
{
    public static void Run()
    {
        Check.Sequence(["b", "a"], Results.Duplicates(["a", "b", "c", "b", "a", "b"]), "the duplicates of a b c b a b", "Duplicates: each name once, in the order of the repetition");
        Check.Sequence([], Results.Duplicates([]), "the duplicates of an empty list", "Duplicates");
        var many = Enumerable.Range(0, 60_000).Select(i => "test " + i).ToArray();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Results.Duplicates(many);
        Check.That(clock.Elapsed.TotalSeconds < 3, "60,000 different names take less than 3 seconds", $"{clock.Elapsed.TotalSeconds:0.0} seconds", "Duplicates: searching a list means reading all of it, for every name");
    }
}

public static class Step6
{
    public static void Run()
    {
        Result[] results = [new("c", "failed", 5), new("a", "failed", 90), new("z", "passed", 500), new("d", "failed", 40), new("b", "failed", 40)];
        Check.Sequence(["a", "b", "d"], Results.SlowestFailed(results, 3), "the three slowest failures", "SlowestFailed: filter, direction, then the tie");
        Check.Sequence(["a", "b", "d", "c"], Results.SlowestFailed(results, 10), "the ten slowest of four failures", "SlowestFailed");
    }
}

public static class Step7
{
    public static void Run()
    {
        var results = new List<Result> { new("login", "failed", 1), new("search", "passed", 1) };
        var failed = Results.FailedNow(results);
        results.Add(new("pay", "failed", 1));
        Check.Sequence(["login"], failed, "the failures at the time of the call", "FailedNow: when does the query run?");
    }
}

public static class Step8
{
    public static void Run()
    {
        var results = Results.Read("""[{ "name": "login", "outcome": "failed", "ms": 120 }, { "name": "pay", "outcome": "passed", "ms": 7 }]""");
        Check.Sequence([new Result("login", "failed", 120), new Result("pay", "passed", 7)], results, "the two results of the file", "Read: upper and lower case in property names");
        Check.Equal(0, Results.Read("null").Count, "the number of results in a file that holds null", "Read: Deserialize can return null");
    }
}
