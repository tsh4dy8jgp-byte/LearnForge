using Labs.Checks;

public sealed class Customer
{
    public string Name { get; set; } = "Ana";
    public int Age { get; set; } = 30;
}

public static class Sample
{
    public static readonly Run[] Runs =
    [
        new("login", "web", "c1", true, 100), new("login", "web", "c1", false, 300),
        new("search", "web", "c1", true, 50), new("search", "web", "c2", false, 50),
        new("pay", "api", "c1", false, 20), new("pay", "api", "c1", false, 40), new("stock", "api", "c1", true, 30),
        new("archive", "batch", "c1", true, 900), new("archive", "batch", "c1", false, 900), new("archive", "batch", "c2", true, 900), new("archive", "batch", "c2", false, 900),
    ];
}

public static class Step1
{
    public static void Run()
    {
        var customer = Queries.Build<Customer>(c => c.Age = 17);
        Check.Equal(("Ana", 17), (customer.Name, customer.Age), "name and age of a built customer", "Build: defaults first, then the change");
        Check.Equal(30, Queries.Build<Customer>().Age, "the age without a change", "Build: change can be null");
        Check.That(!ReferenceEquals(Queries.Build<Customer>(), Queries.Build<Customer>()), "a new object for every call", "the same object twice", "Build");
    }
}

public static class Step2
{
    public static void Run()
    {
        Check.Equal("pear", Queries.Highest(["fig", "pear", "kiwi"], s => s.Length), "the longest of fig, pear and kiwi", "Highest: the first one wins a tie");
        Check.Equal(new DateOnly(2027, 2, 1), Queries.Highest([new DateOnly(2027, 1, 9), new DateOnly(2027, 2, 1)], d => d), "the latest date", "Highest: keys of any type that can be ordered");
        Check.Equal(-1, Queries.Highest([-5, -1, -3], n => n), "the highest of -5, -1 and -3", "Highest: where the comparison starts");
        Check.Throws<InvalidOperationException>(() => Queries.Highest(Array.Empty<int>(), n => n), "Highest of nothing", "Highest: an empty sequence");
    }
}

public static class Step3
{
    public static void Run() => Check.Sequence(["archive", "login"], Queries.Flaky(Sample.Runs), "the flaky tests",
        "Flaky: search failed on another commit, and pay never passed, so neither is flaky. Each name appears once");
}

public static class Step4
{
    public static void Run()
    {
        var summary = Queries.Summarize(Sample.Runs);
        Check.Sequence(["api", "batch", "web"], summary.Select(s => s.Suite), "the suites, which all have two failures", "Summarize: the order for equal failures");
        Check.Equal(new SuiteSummary("api", 3, 2, 30), summary[0], "the summary of api", "Summarize: count, failures and average of one group");
        Check.Sequence(["b", "a"], Queries.Summarize([new("x", "a", "c", true, 1), new("y", "b", "c", false, 1)]).Select(s => s.Suite), "the suites when only b failed", "Summarize: the most failures first");
    }
}

public static class Step5
{
    public static void Run() => Check.Sequence(["export: not run", "login: failed", "search: failed", "stock: passed"],
        Queries.AgainstPlan(["export", "login", "search", "stock"], Sample.Runs), "the plan with its results", "AgainstPlan: tests without a run, and the last run of a test");
}

public static class Step6
{
    public static void Run()
    {
        var reads = 0;
        IEnumerable<Run> Download() { reads++; foreach (var run in Sample.Runs) yield return run; }
        var (passed, failed) = Queries.Split(Download());
        Check.Equal((5, 6), (passed.Count, failed.Count), "the number of passed and failed runs", "Split");
        Check.Equal(1, reads, "the number of times the source was read", "Split: every LINQ query on runs starts the download again");
    }
}

public static class Step7
{
    public static void Run()
    {
        int[] values = [40, 10, 30, 20];
        Check.Equal(20, Queries.Percentile(values, 50), "the 50th percentile of 10, 20, 30 and 40", "Percentile: ranks start at 1, positions in an array at 0");
        Check.Equal(40, Queries.Percentile(values, 95), "the 95th percentile", "Percentile: round the rank up");
        Check.Equal(10, Queries.Percentile(values, 0), "the 0th percentile", "Percentile: the lowest rank is 1");
        Check.Equal(7, Queries.Percentile(Enumerable.Range(1, 100), 7), "the 7th percentile of 1 to 100", "Percentile: 0.07 * 100 is a little more than 7 as a double");
        Check.Throws<ArgumentException>(() => Queries.Percentile([], 50), "the percentile of nothing", "Percentile: an empty sequence");
    }
}

public static class Step8
{
    public static void Run()
    {
        static string Show<T>(IReadOnlyList<IReadOnlyList<T>> workers) => string.Join(" | ", workers.Select(w => string.Join(" ", w)));
        var calls = 0;
        var spread = Shards.Spread(["a2", "b9", "c4", "d4", "e5"], t => { calls++; return t[1] - '0'; }, 2);
        Check.Equal("b9 d4 | e5 c4 a2", Show(spread), "the tests of two workers", "Spread: the most expensive first, then always the worker with the lowest total");
        Check.Equal(5, calls, "the number of calls of cost for five tests", "Spread: cost may be slow");
        Check.Equal("x0 y0 | ", Show(Shards.Spread(["x0", "y0"], _ => 0L, 2)), "two tests without any cost", "Spread: the lower index wins every tie");
        Check.Equal(3, Shards.Spread<string>([], _ => 1, 3).Count, "the number of lists for three workers and no tests", "Spread: empty workers");
        Check.Throws<ArgumentOutOfRangeException>(() => Shards.Spread([1], _ => 1, 0), "zero workers", "Spread: the number of workers");
    }
}

public static class Step9
{
    public static void Run()
    {
        var reads = 0;
        IEnumerable<(string Suite, int Id)> Source() { reads++; yield return ("cart", 1); yield return ("pay", 2); yield return ("cart", 3); }
        Dictionary<string, List<(string Suite, int Id)>> index = Memory.Index(Source(), r => r.Suite);
        Check.Sequence([1, 3], index.GetValueOrDefault("cart")?.Select(r => r.Id), "the items for cart", "Index: keep every item of a key");
        Check.Equal((2, 1), (index.Count, reads), "the number of keys, and how often the source was read", "Index: read the source once");
        Check.Equal(2, Memory.Index([1, 2, 3], n => n % 2 == 0)[false].Count, "the odd numbers in an index of int by bool", "Index: no type may be fixed");
    }
}
