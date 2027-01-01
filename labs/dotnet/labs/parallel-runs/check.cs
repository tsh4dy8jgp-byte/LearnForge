using System.Collections.Concurrent;
using Labs.Checks;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using Check = Labs.Checks.Check;

public static class Step1
{
    public static async Task Run()
    {
        using var together = new Barrier(8);
        var wrong = 0;
        async Task Test(string name)
        {
            together.SignalAndWait();
            Session.User = name;
            await Task.Delay(30);
            if (Session.User != name) Interlocked.Increment(ref wrong);
            await Task.Delay(30).ConfigureAwait(false);
            if (Session.User != name) Interlocked.Increment(ref wrong);
        }
        ThreadPool.SetMinThreads(16, 16);
        await Task.WhenAll(Enumerable.Range(1, 8).Select(i => Task.Run(() => Test("user" + i))));
        Check.That(wrong == 0, "the user of each test stays its own, also after an await", $"{wrong} of 16 looks found somebody else or nobody", "Session.User");
    }
}

public static class Step2
{
    public static void Run()
    {
        var tests = NUnitSuite.Tests(NUnitSuite.Run(typeof(ShopPages).Assembly, [typeof(ShopPages)], workers: 4));
        Check.That(tests.All(t => t.ResultState.Status == TestStatus.Passed), "every test is green with four workers", tests.FirstOrDefault(t => t.ResultState.Status != TestStatus.Passed) is { } bad ? $"{bad.Name}: {bad.Message?.Trim()}" : "", "ShopPages: one browser for each test");
        Check.Equal(4, Browser.Opened, "the number of browsers that were started, one for each test", "ShopPages");
        Check.Equal(0, Browser.Open, "the browsers that are still open after the run", "ShopPages: TearDown");
    }
}

public static class Step3
{
    public static void Run()
    {
        var all = Enumerable.Range(0, 2000).AsParallel().Select(_ => Unique.Email("ana")).ToArray();
        Check.Equal(2000, all.Distinct().Count(), "2000 calls give 2000 different addresses", "Unique.Email");
        Check.That(all.All(a => a.StartsWith("ana+") && a.EndsWith("@shop.test") && a.Length <= 40), "ana+SOMETHING@shop.test with at most 40 characters", all[0], "Unique.Email");
        var mine = all.Concat(Enumerable.Range(0, 2000).Select(_ => Unique.Email("ana"))).Select(a => a[4..^10]).ToArray();
        Check.That(!mine.All(m => long.TryParse(m, out _)), "something that another process does not have too: no counter and no time", all[0], "Unique.Email");
    }
}

public static class Step4
{
    public static void Run()
    {
        var suite = NUnitSuite.Run(typeof(ClockTests).Assembly, [typeof(ClockTests)], workers: 4);
        var scopes = NUnitSuite.Tests(suite).ToDictionary(t => t.Name, t => t.Test.Properties.Get(PropertyNames.ParallelScope) as ParallelScope? ?? ParallelScope.Default);
        foreach (var name in new[] { "Leap_day", "New_year" })
            Check.That(scopes[name].HasFlag(ParallelScope.None), $"{name} runs alone", "it runs beside other tests", "ClockTests");
        Check.That(!scopes["Price"].HasFlag(ParallelScope.None) && !scopes["Tax"].HasFlag(ParallelScope.None)
            && suite.Children.SelectMany(All).All(t => t.Name != "ClockTests" || t.Properties.Get(PropertyNames.ParallelScope) is not ParallelScope.None), "Price and Tax stay parallel", "they run alone too", "ClockTests: only the tests that change the clock");
    }
    private static IEnumerable<ITest> All(ITestResult result) => result.Children.SelectMany(All).Prepend(result.Test);
}

public static class Step5
{
    public static async Task Run()
    {
        var accounts = new Accounts("acc-1", "acc-2");
        var busy = new ConcurrentDictionary<string, bool>();
        int now = 0, most = 0, clash = 0;
        await Task.WhenAll(Enumerable.Range(0, 10).Select(i => Task.Run(async () =>
        {
            await using var lease = await accounts.Lease(CancellationToken.None);
            if (!busy.TryAdd(lease.Account, true)) Interlocked.Increment(ref clash);
            InterlockedMax(ref most, Interlocked.Increment(ref now));
            await Task.Delay(10);
            Interlocked.Decrement(ref now);
            busy.TryRemove(lease.Account, out bool _);
        }))).WaitAsync(TimeSpan.FromSeconds(5));
        Check.Equal(0, clash, "how often two tests had the same account", "Accounts.Lease");
        Check.Equal(2, most, "how many accounts were in use at the same time", "Accounts.Lease");
        var one = await accounts.Lease(CancellationToken.None);
        await one.DisposeAsync(); await one.DisposeAsync();
        var (a, b) = (await accounts.Lease(CancellationToken.None), await accounts.Lease(CancellationToken.None));
        using var soon = new CancellationTokenSource(150);
        var third = accounts.Lease(soon.Token).AsTask();
        var ended = await Task.WhenAny(third, Task.Delay(3000)) == third;
        Check.That(!third.IsCompletedSuccessfully, "a third lease waits, also when one was given back twice", "it got an account that is in use", "Lease.DisposeAsync: the second call does nothing");
        Check.That(ended && third.IsCanceled, "waiting for an account can be cancelled", "it waits for ever", "Accounts.Lease: the token");
    }
    private static void InterlockedMax(ref int target, int value) { int seen; while ((seen = target) < value && Interlocked.CompareExchange(ref target, value, seen) != seen) { } }
}

public static class Step6
{
    public static void Run()
    {
        var before = Enumerable.Range(1, 200).Select(i => "t" + i).ToArray();
        var runs = 0;
        Func<string[], bool> World(string polluter, bool alone = true) => order => { runs++; var at = Array.IndexOf(order, "victim"); return at < 0 || alone && !order[..at].Contains(polluter); };
        foreach (var guilty in new[] { "t1", "t137", "t200" })
        {
            runs = 0;
            Check.Equal(guilty, Polluter.Find("victim", before, World(guilty)), $"the test that disturbs, out of 200", "Find");
            Check.That(runs <= 12, "at most 12 runs for 200 tests", $"{runs} runs", "Find: halve the candidates");
        }
        Check.Equal("fails alone", Polluter.Find("victim", before, World("t1", alone: false)), "the answer when the victim needs no help to fail (fails alone)", "Find");
        Check.Equal("not found", Polluter.Find("victim", before, World("another")), "the answer when everything is green this time (not found)", "Find");
        Check.Equal("not found", Polluter.Find("victim", [], World("t1")), "the answer when no test comes before", "Find");
    }
}
