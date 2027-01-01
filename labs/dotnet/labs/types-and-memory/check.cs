using Labs.Checks;

public static class Step1
{
    public static void Run()
    {
        var timings = new List<TestTiming> { new() { Name = "login", Milliseconds = 90 }, new() { Name = "search", Milliseconds = 40, Retries = 2 } };
        Timings.AddRetry(timings, 1);
        Check.Equal(3, timings[1].Retries, "Retries of the second timing in the list after AddRetry", "AddRetry: which copy did you change?");
        Check.Equal("search", timings[1].Name, "Name of that timing", "AddRetry: the other fields stay as they are");
        Check.Equal(0, timings[0].Retries, "Retries of the first timing", "AddRetry: only one element changes");
    }
}

public static class Step2
{
    public static void Run()
    {
        var slowest = 100;
        Timings.Raise(ref slowest, 250);
        Check.Equal(250, slowest, "the caller's variable after Raise(ref slowest, 250)", "Raise");
        Timings.Raise(ref slowest, 30);
        Check.Equal(250, slowest, "the caller's variable after a lower candidate", "Raise: the condition");
    }
}

public static class Step3
{
    public static void Run()
    {
        Check.Equal(true, Timings.TryParse("login works;120", out var timing), "TryParse(\"login works;120\")", "TryParse: the good case");
        Check.Equal(("login works", 120), (timing.Name, timing.Milliseconds), "name and milliseconds", "TryParse: what you put into timing");
        foreach (var bad in new[] { null, "", "login", "login;", ";120", "login;fast", "login;-5", "a;1;2", "login;99999999999" })
        {
            bool parsed;
            TestTiming rest;
            try { parsed = Timings.TryParse(bad, out rest); }
            catch (NotImplementedException) { throw; }
            catch (Exception error) { Check.Fail($"TryParse({Check.Show(bad)}) returns false", $"it throws {error.GetType().Name}", "TryParse: bad input is normal here, so no exception"); return; }
            Check.Equal(false, parsed, $"TryParse({Check.Show(bad)})", "TryParse: the conditions for a good line");
            Check.That(rest.Name is null && rest.Milliseconds == 0, "an empty timing when TryParse returns false", $"Name {Check.Show(rest.Name)}, Milliseconds {rest.Milliseconds}", "TryParse: what the caller gets after false");
        }
    }
}

public static class Step4
{
    public static void Run()
    {
        TestTiming[] timings = [new() { Name = "a", Milliseconds = 5 }, new() { Name = "b", Milliseconds = 90 }, new() { Name = "c", Milliseconds = 40 }];
        ref var slowest = ref Timings.Slowest(timings);
        Check.Equal("b", slowest.Name, "the slowest timing", "Slowest: the comparison");
        slowest.Retries = 7;
        Check.Equal(7, timings[1].Retries, "Retries in the array after writing through the result", "Slowest: return the element itself, not a local copy");
        Check.Equal("x", Timings.Slowest([new() { Name = "x", Milliseconds = 1 }]).Name, "the slowest of one timing", "Slowest: where the loop starts");
    }
}

public static class Step5
{
    public static void Run()
    {
        Check.Equal(6L, Timings.Sum([1, 2, 3]), "the sum of three boxed ints", "Sum");
        Check.Equal(5_000_000_007L, Timings.Sum([7, 5_000_000_000L]), "the sum of a boxed int and a boxed long", "Sum: a box can be opened only as the type that went in");
        Check.Equal(4L, Timings.Sum([4, "90", null, 2.5]), "the sum when cells hold text, nothing and a double", "Sum: cells that are not int or long");
    }
}

public static class Step6
{
    public static void Run()
    {
        var left = new TestId("api", 7);
        Check.Equal(true, left.Equals(new TestId(new string("api"), 7)), "Equals for the same suite and number", "TestId.Equals");
        Check.Equal(false, left.Equals(new TestId("api", 8)), "Equals for another number", "TestId.Equals");
        Check.Equal(false, left.Equals(new TestId("web", 7)), "Equals for another suite", "TestId.Equals");
        Check.Equal(left.GetHashCode(), new TestId(new string("api"), 7).GetHashCode(), "the hash code of an equal value", "TestId.GetHashCode");
        Check.Equal(true, left.Equals((object)new TestId("api", 7)), "Equals(object) for an equal value", "TestId.Equals(object)");

        var known = new HashSet<TestId>();
        for (var i = 0; i < 1000; i++) known.Add(new TestId("api", i));
        Lookups(known, 100); // The first calls pay for compilation.
        var allocated = Lookups(known, 10_000);
        Check.That(allocated < 10_000, "10,000 lookups in a HashSet allocate almost nothing", $"{allocated:N0} bytes", "TestId: which interface lets a HashSet compare without putting the struct in an object?");
    }

    private static long Lookups(HashSet<TestId> known, int count)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < count; i++) known.Contains(new TestId("api", i % 1000));
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}

public static class Step7
{
    public static void Run()
    {
        var state = new RunState { Passed = 3, Failed = ["login"] };
        var snapshot = state.Snapshot();
        state.Passed++;
        state.Failed.Add("search");
        Check.Equal(3, snapshot.Passed, "Passed in the snapshot after the run went on", "Snapshot");
        Check.Sequence(["login"], snapshot.Failed, "Failed in the snapshot after the run went on", "Snapshot: copying the struct copies the reference to the list, not the list");
    }
}

public static class Step8
{
    public static void Run()
    {
        static TestTiming Timing(string name, int milliseconds) => new() { Name = name, Milliseconds = milliseconds };
        static string Names(TimingBuffer buffer) => string.Join(" ", Enumerable.Range(0, buffer.Count).Select(i => buffer[i].Name));

        Check.Throws<ArgumentOutOfRangeException>(() => new TimingBuffer(0), "new TimingBuffer(0)", "the constructor");
        var buffer = new TimingBuffer(3);
        Check.Equal(0, buffer.Count, "Count of a new buffer", "Count");
        Check.Equal(false, buffer.TryGetSlowest(out _), "TryGetSlowest on an empty buffer", "TryGetSlowest");
        Check.Throws<ArgumentOutOfRangeException>(() => _ = buffer[0].Name, "buffer[0] on an empty buffer", "the indexer: the limit is Count, not the capacity");
        foreach (var (name, milliseconds) in new[] { ("a", 50), ("b", 10) }) buffer.Add(Timing(name, milliseconds));
        Check.Equal("a b", Names(buffer), "the timings from oldest to newest", "Add");
        Check.Throws<ArgumentOutOfRangeException>(() => _ = buffer[2].Name, "buffer[2] with two timings", "the indexer: the limit is Count, not the capacity");
        foreach (var (name, milliseconds) in new[] { ("c", 30), ("d", 30), ("e", 20) }) buffer.Add(Timing(name, milliseconds));
        Check.Equal("c d e", Names(buffer), "the timings after five were added to a buffer of three", "Add and the indexer: where is the oldest now?");
        Check.Equal(3, buffer.Count, "Count of a full buffer", "Count");
        buffer.TryGetSlowest(out var slowest);
        Check.Equal("c", slowest.Name, "the slowest of c (30), d (30) and e (20)", "TryGetSlowest: the older one wins a tie, and dropped timings no longer count");
        Check.Throws<ArgumentOutOfRangeException>(() => _ = buffer[-1].Name, "buffer[-1]", "the indexer");

        var timing = Timing("x", 1);
        buffer.Add(timing);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10_000; i++) buffer.Add(timing);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Check.That(allocated < 1000, "10,000 calls of Add allocate nothing", $"{allocated:N0} bytes", "Add: reuse the array from the constructor");
    }
}

public static class Step9
{
    public static void Run()
    {
        Check.Equal((true, 17), (Memory.TryBuild("build-17", out var number), number), "the answer and the number for build-17", "TryBuild");
        foreach (var text in new[] { null, "", "17", "build-", "build-x", "Build-17" })
            Check.Equal((false, 0), (Memory.TryBuild(text, out number), number), $"the answer and the number for {Check.Show(text)}", "TryBuild: a refused text leaves 0");
    }
}
