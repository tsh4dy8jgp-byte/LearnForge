// Runs the cross-check "A safe parallel suite" of the course. "lab verify-course" substitutes each combination of the three
// slots, runs all 27 combinations against four situations, and compares stdout with the pack outcome table.
using System.Collections.Concurrent;

foreach (var situation in new[] { "two-workers", "fault-in-lease", "ten-on-two", "cleanup-throw" })
{
    var (state, result) = await RunSituation(situation);
    Console.WriteLine($"{situation}|State={state}|Result={result}");
}

static async Task<(string State, string Result)> RunSituation(string situation)
{
    if (situation == "two-workers")
    {
        var a = SuiteLab.NewScope();
        var b = SuiteLab.NewScope();
        a.Items.Add("tea");
        b.Items.Add("cup");
        var isolated = a.Items.Count == 1 && b.Items.Count == 1;
        return (isolated ? "isolated" : "mixed", isolated ? "green" : "red");
    }
    if (situation == "fault-in-lease")
    {
        var pool = new LeaseLab(["acc-1"]);
        try
        {
            await SuiteLab.UseAccount(pool, () => throw new InvalidOperationException("boom"));
        }
        catch (InvalidOperationException) { }
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(150));
        try
        {
            await SuiteLab.UseAccount(pool, () => Task.CompletedTask, cts.Token);
            return ("returned", "next test ran");
        }
        catch (OperationCanceledException)
        {
            return ("leaked", "deadlock");
        }
    }
    if (situation == "ten-on-two")
    {
        var pool = new LeaseLab(["acc-1", "acc-2"]);
        var active = 0;
        var maxActive = 0;
        var completed = 0;
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
        {
            await SuiteLab.UseAccount(pool, async () =>
            {
                var now = Interlocked.Increment(ref active);
                int prev;
                while (now > (prev = maxActive)) Interlocked.CompareExchange(ref maxActive, now, prev);
                await Task.Delay(10);
                Interlocked.Decrement(ref active);
                Interlocked.Increment(ref completed);
            }, cts.Token);
        }));
        var ok = maxActive <= 2 && completed == 10;
        return ($"max {maxActive}", ok ? "bounded" : "collision");
    }
    // cleanup-throw
    var ran = 0;
    Func<Task> cleanup = async () => { await Task.Yield(); Interlocked.Increment(ref ran); throw new IOException("user not deleted"); };
    cleanup += async () => { await Task.Yield(); Interlocked.Increment(ref ran); };
    var sawFault = false;
    try { await SuiteLab.RunCleanup(cleanup); }
    catch (IOException) { sawFault = true; }
    catch (AggregateException agg) when (agg.InnerExceptions.Any(e => e is IOException)) { sawFault = true; }
    return (sawFault ? "fault seen" : "fault lost", ran == 2 ? "all ran" : $"ran {ran}");
}

sealed class TestScope
{
    public List<string> Items { get; } = [];
}

sealed class LeaseLab(IEnumerable<string> accounts)
{
    public ConcurrentQueue<string> Available { get; } = new(accounts);
    public SemaphoreSlim Gate { get; } = new(accounts.Count());
}

static class SuiteLab
{
    private static readonly TestScope Shared = new();
    /* slot:state */
    /* slot:lease */
    /* slot:cleanup */
}
