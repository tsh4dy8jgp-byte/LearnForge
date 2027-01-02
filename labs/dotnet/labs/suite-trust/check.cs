using Labs.Checks;

public static class Step1
{
    public static void Run()
    {
        Run[] runs = [new("pay", "a", false), new("pay", "a", true), new("login", "a", false), new("login", "b", true), new("cart", "a", true), new("cart", "a", true), new("add", "b", true), new("add", "b", false), new("add", "c", false), new("add", "c", true)];
        Check.Sequence(["add", "pay"], Trust.Flaky(runs), "the flaky tests: green and red on the same commit, each name once", "Trust.Flaky");
        Check.Sequence([], Trust.Flaky([]), "no runs at all", "Trust.Flaky");
    }
}

public static class Step2
{
    public static void Run()
    {
        foreach (var (tests, rate, expected) in new[] { (300, 0.005, 0.222), (10, 0.005, 0.951), (300, 0.0, 1.0), (1000, 0.01, 0.0) })
            Check.Equal(expected, Math.Round(Trust.ChanceOfGreen(tests, rate), 3), $"the chance that {tests} tests with a rate of {rate * 100:0.#}% are all green", "Trust.ChanceOfGreen");
    }
}

public static class Step3
{
    public static void Run()
    {
        Check.Equal(0.75, Trust.FalseAlarms([Cause.Product, Cause.Test, Cause.Environment, Cause.Test, null, null]), "the share of false alarms in 1 fault of the product, 3 others and 2 failures without a cause", "Trust.FalseAlarms");
        Check.Equal(0.0, Trust.FalseAlarms([Cause.Product]), "the share when the product was always to blame", "Trust.FalseAlarms");
        double? none = 0;
        try { none = Trust.FalseAlarms([null]); } catch (DivideByZeroException) { }
        Check.Equal(null, none, "the answer without any explained failure", "Trust.FalseAlarms");
    }
}

public static class Step4
{
    public static void Run()
    {
        Result Green(string t) => new(t, true);
        var many = Enumerable.Range(1, 99).Select(i => Green("t" + i)).ToArray();
        foreach (var (results, expected, what) in new (Result[], string, string)[] {
            ([], "no-go: nothing ran", "a run without results"), (many, "go", "99 green tests"),
            ([.. many, new("pay", false)], "no-go: nobody knows why pay is red", "99 green tests and a failure without a cause"),
            ([.. many.Take(95), new("tax", false, Cause.Product, Accepted: true), new("grid", false, Cause.Environment), new("text", false, Cause.Test), new("logo", false, Cause.Test), new("charge", false, Accepted: true)], "no-go: nobody knows why charge is red", "an unexplained failure cannot be waived"),
            ([.. many, new("pay", false, Cause.Product)], "no-go: pay found a fault of the product", "a fault of the product"),
            ([.. many, new("logo", false, Cause.Product, Accepted: true)], "go", "a fault of the product that has been accepted"),
            ([Green("a"), new("b", false, Cause.Environment), new("c", false, Cause.Test)], "go", "two failures of three, with known causes outside of the product"),
            ([new("x", false, Cause.Product), new("y", false)], "no-go: nobody knows why y is red", "a fault of the product and a failure without a cause") })
            Check.Equal(expected, Release.Decide(results), what, "Release.Decide");
    }
}

public static class Step5
{
    public static void Run()
    {
        var today = new DateOnly(2030, 3, 15);
        Parked[] parked = [new("fresh", "ana", today.AddDays(-1)), new("last day", "ben", today.AddDays(-14)), new("late", "ana", today.AddDays(-15)), new("nobody", "", today), new("blank", "  ", today)];
        Check.Sequence(["late", "nobody", "blank"], Release.Overdue(parked, today), "the entries that break the rule (the 14th day is still fine)", "Release.Overdue");
    }
}

public static class Step6
{
    public static void Run()
    {
        List<Run> runs = [];
        void Add(string test, string commit, params bool[] results) => runs.AddRange(results.Select(r => new Run(test, commit, r)));
        foreach (var commit in new[] { "a", "b", "c", "d" }) { Add("calm", commit, true); Add("pay", commit, commit is "a" or "b" ? [false, true] : [true]); Add("login", commit, commit is "c" or "d" ? [true, false] : [true]); }
        Add("search", "a", false, false, false, false, true); Add("broken", "a", false, false); Add("upload", "a", true, false); Add("upload", "b", true);
        Check.Sequence(["login: flaky on 2 of 4 commits", "pay: flaky on 2 of 4 commits", "search: flaky on 1 of 1 commits"], Weekly.Worst(runs, 3), "the three worst tests (many runs on one commit are counted once)", "Weekly.Worst");
        Check.Equal(4, Weekly.Worst(runs, 10).Length, "the number of lines when ten are asked for: only flaky tests", "Weekly.Worst");
        Check.Sequence([], Weekly.Worst([], 3), "no runs", "Weekly.Worst");
    }
}
