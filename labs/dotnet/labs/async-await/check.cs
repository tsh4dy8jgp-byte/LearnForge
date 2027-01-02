using Labs.Checks;
using Microsoft.Extensions.Time.Testing;

public static class Step1
{
    public static async Task Run()
    {
        var answer = new TaskCompletionSource<Order>();
        var call = Task.Run(() => (object)Loading.Describe(() => answer.Task));
        if (await Task.WhenAny(call, Task.Delay(2000)) != call)
            Check.Fail("Describe returns a task at once, while the order is still on its way", "it blocks the thread until the order is there", "Describe: await instead of Result or Wait");
        var text = (Task<string>)await call;
        Check.Equal(false, text.IsCompleted, "whether the text is ready before the order is", "Describe");
        answer.SetResult(new(7, "paid"));
        Check.Equal("order 7: paid", await text, "the text", "Describe");
    }
}

/// <summary>Loads that end when the check says so.</summary>
public sealed class Manual
{
    private readonly Dictionary<int, TaskCompletionSource<Order>> open = [];
    public readonly List<int> Started = [];
    public int Running, Most;
    public async Task<Order> Load(int id)
    {
        TaskCompletionSource<Order> source;
        lock (open) { Started.Add(id); Most = Math.Max(Most, ++Running); open[id] = source = new(TaskCreationOptions.RunContinuationsAsynchronously); }
        try { return await source.Task; }
        finally { lock (open) Running--; }
    }
    public void Finish(int id) { lock (open) open[id].SetResult(new(id, "ok")); }
    public void Fail(int id) { lock (open) open[id].SetException(new InvalidOperationException("no order " + id)); }
    public async Task<bool> HasStarted(int count)
    {
        for (var i = 0; i < 100; i++) { lock (open) if (Started.Count >= count) return true; await Task.Delay(10); }
        return false;
    }
}

public static class Step2
{
    public static async Task Run()
    {
        var manual = new Manual();
        var all = Loading.All([1, 2, 3], manual.Load);
        Check.That(await manual.HasStarted(3), "three loads that run at the same time", $"only {manual.Started.Count} started before the first one ended", "All: start all tasks, then wait");
        manual.Finish(3); manual.Finish(1); manual.Finish(2);
        Check.Sequence([1, 2, 3], (await all).Select(o => o.Id), "the orders, of which 3 arrived first", "All: the order of the ids");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        var manual = new Manual();
        var some = Loading.Some([1, 2, 3, 4, 5], manual.Load, 2);
        Check.That(await manual.HasStarted(2), "two loads at the same time", $"{manual.Started.Count}", "Some: atMost is 2");
        await Task.Delay(50);
        Check.Equal(2, manual.Started.Count, "the loads that run with atMost 2", "Some: get a permit before you load");
        for (var i = 1; i <= 5; i++) { Check.That(await manual.HasStarted(i), $"load {i} starts when another ends", "it never starts", "Some: give the permit back"); manual.Finish(i); }
        Check.Sequence([1, 2, 3, 4, 5], (await some).Select(o => o.Id), "the orders", "Some");
        Check.Equal(2, manual.Most, "the highest number of loads at one moment", "Some");

        var second = new Manual();
        var failing = Loading.Some([1, 2, 3], second.Load, 1);
        await second.HasStarted(1);
        second.Fail(1);
        Check.That(await second.HasStarted(2), "the second load starts after the first one failed", "it never starts", "Some: release the permit in finally");
        second.Finish(2); await second.HasStarted(3); second.Finish(3);
        await Check.ThrowsAsync<InvalidOperationException>(() => failing, "the result when one load failed", "Some");
    }
}

public static class Step4
{
    public static async Task Run()
    {
        var done = 0;
        Func<Task> good = async () => { await Task.Delay(30); Interlocked.Increment(ref done); };
        Func<Task> late = async () => { await Task.Delay(20); throw new IOException("file locked"); };
        Func<Task> early = async () => { await Task.Yield(); throw new TimeoutException("server gone"); };
        Func<Task> atOnce = () => throw new ArgumentException("no id");
        Check.Sequence(["file locked", "server gone"], await Loading.Cleanup([good, late, early]), "the messages of two failures", "Cleanup: all of them, in the order of the list");
        Check.Equal(1, done, "the cleanups that worked", "Cleanup: wait for all");
        Check.Sequence(["no id", "server gone"], await Loading.Cleanup([atOnce, early]), "the messages when one throws before it returns a task", "Cleanup: call it inside the try");
        Check.Sequence([], await Loading.Cleanup([]), "the messages of no cleanups", "Cleanup");
    }
}

public static class Step5
{
    private static async Task<bool> Play(FakeTimeProvider clock, Task<bool> task)
    {
        for (var i = 0; i < 400 && !task.IsCompleted; i++) { await Task.Delay(2); if (!task.IsCompleted) clock.Advance(TimeSpan.FromMilliseconds(50)); }
        if (!task.IsCompleted) Check.Fail("an answer after at most 20 seconds of the given clock", "none", "Until: use the clock for the timeout and for the pause");
        return await task;
    }

    public static async Task Run()
    {
        var clock = new FakeTimeProvider();
        var asked = new List<double>();
        var start = clock.GetUtcNow();
        Task<bool> Ask(int yesAt) { asked.Add((clock.GetUtcNow() - start).TotalMilliseconds); return Task.FromResult(asked.Count == yesAt); }
        Check.Equal(true, await Loading.Until(() => Ask(1), TimeSpan.FromHours(1), TimeSpan.FromMinutes(5), clock), "a condition that holds at once", "Until: ask before you wait");
        asked.Clear();
        Check.Equal(true, await Play(clock, Loading.Until(() => Ask(3), TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(200), clock)), "a condition that holds at the third question", "Until");
        Check.Equal(3, asked.Count, "the number of questions", "Until: a pause after each no");
        asked.Clear(); start = clock.GetUtcNow();
        Check.Equal(false, await Play(clock, Loading.Until(() => Ask(-1), TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(200), clock)), "a condition that never holds", "Until");
        Check.Sequence([0, 200, 400, 600, 800, 1000], asked, "the milliseconds at which a condition was asked that never holds", "Until: one last question when the time is over");
    }
}

public static class Step6
{
    public static async Task Run()
    {
        var pages = new List<int>();
        string[][] data = [["ana", "ben"], ["cid"], []];
        Task<string[]> Page(int number, CancellationToken cancel) { cancel.ThrowIfCancellationRequested(); pages.Add(number); return Task.FromResult(data[number - 1]); }
        var names = new List<string>();
        await foreach (var name in Loading.Names(Page)) names.Add(name);
        Check.Sequence(["ana", "ben", "cid"], names, "the names of two pages", "Names");
        Check.Sequence([1, 2, 3], pages, "the pages that were loaded", "Names: stop at the empty page");
        pages.Clear();
        await foreach (var name in Loading.Names(Page)) break;
        Check.Sequence([1], pages, "the pages that were loaded for the first name only", "Names: load a page only when it is needed");
        using var cancel = new CancellationTokenSource();
        await Check.ThrowsAsync<OperationCanceledException>(async () => { await foreach (var name in Loading.Names(Page).WithCancellation(cancel.Token)) cancel.Cancel(); }, "the next page after a cancellation", "Names: pass the token to page");
    }
}

public static class Step7
{
    private sealed class Fake : IOrders
    {
        public readonly List<string> Log = [];
        public async Task<int> Create() { await Task.Delay(10); Log.Add("create"); return 42; }
        public async Task Delete(int id) { await Task.Delay(30); Log.Add("delete " + id); }
    }

    public static async Task Run()
    {
        var orders = new Fake();
        await using (var order = await TempOrder.Create(orders))
        {
            Check.Equal(42, order.Id, "the id of the order", "TempOrder.Create");
            orders.Log.Add("test");
        }
        Check.Sequence(["create", "test", "delete 42"], orders.Log, "what happened", "DisposeAsync: wait until the order is deleted");
    }
}

public static class Step8
{
    public static async Task Run()
    {
        var data = new SharedData<string, int>();
        var created = 0;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<int> Slow(string key) { var n = Interlocked.Increment(ref created); await gate.Task; return n; }
        var all = Enumerable.Range(0, 50).Select(_ => Task.Run(() => data.Get("user", Slow))).ToArray();
        await Task.Delay(100);
        var other = data.Get("product", _ => Task.FromResult(99));
        Check.That(await Task.WhenAny(other, Task.Delay(2000)) == other, "another key is ready at once", "it waits for the first key", "Get: different keys");
        gate.SetResult();
        Check.That((await Task.WhenAll(all)).All(v => v == 1), "50 callers get the same value", "they got different ones", "Get");
        Check.Equal(1, created, "how often the value was created for 50 callers at the same time", "Get: remember the task, not the finished value");

        foreach (var atOnce in new[] { false, true })
        {
            var calls = 0;
            Task<int> Fails(string key)
            {
                calls++;
                if (atOnce) throw new IOException("no server");
                return Later();
                static async Task<int> Later() { await Task.Delay(20); throw new IOException("no server"); }
            }
            var key = "broken" + atOnce;
            await Check.ThrowsAsync<IOException>(() => data.Get(key, Fails), "a creation that fails", "Get");
            var again = 0;
            try { again = await data.Get(key, _ => Task.FromResult(5)); }
            catch (IOException) { Check.Fail("a new attempt after a creation that failed", "the old IOException again", "Get: do not remember a failure"); }
            Check.Equal(5, again, $"the next call after a creation that {(atOnce ? "threw at once" : "failed later")}", "Get: do not remember a failure");
        }

        var second = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancel = new CancellationTokenSource();
        var first = data.Get("shared", _ => second.Task, cancel.Token);
        var patient = data.Get("shared", _ => Task.FromResult(-1));
        cancel.Cancel();
        if (await Task.WhenAny(first, Task.Delay(2000)) != first) Check.Fail("a cancelled caller stops waiting", "it still waits", "Get: Task.WaitAsync");
        await Check.ThrowsAsync<OperationCanceledException>(() => first, "the caller that cancels", "Get");
        second.SetResult(8);
        Check.Equal(8, await patient, "the value for the caller that did not cancel", "Get: the creation goes on for the others");
    }
}

public static class Step9
{
    public static async Task Run()
    {
        var bothStarted = new TaskCompletionSource();
        var started = 0;
        async Task<T> Load<T>(T value) { if (Interlocked.Increment(ref started) == 2) bothStarted.SetResult(); await bothStarted.Task; return value; }
        var call = Memory.Both(() => Load(7), () => Load("ana"));
        if (await Task.WhenAny(call, Task.Delay(2000)) != call) Check.Fail("two requests that run together", "the second did not start while the first was running", "Both: start both before the first await");
        (int, string) result = await call;
        Check.Equal((7, "ana"), result, "the two results", "Both");

        static async Task<T> Fail<T>(string message) { await Task.Yield(); throw new IOException(message); }
        var error = await Check.ThrowsAsync<AggregateException>(() => Memory.Both(() => Fail<int>("user"), () => Fail<string>("order")), "two requests that fail", "Both: await shows one failure only");
        Check.Sequence(["order", "user"], error.InnerExceptions.Select(e => e.Message).Order(), "the failures", "Both: the task of WhenAll has all of them");

        using var stop = new CancellationTokenSource();
        stop.Cancel();
        await Check.ThrowsAsync<OperationCanceledException>(() => Memory.Both(() => Task.FromCanceled<int>(stop.Token), () => Task.FromResult("done")), "cancellation with no faults", "Both: preserve cancellation");
        var startedSecond = false;
        var mixed = await Check.ThrowsAsync<AggregateException>(() => Memory.Both<int, string>(
            () => throw new IOException("setup"),
            () => { startedSecond = true; return Task.FromException<string>(new IOException("remote")); }),
            "a factory that throws before it returns a task", "Both: capture an immediate throw");
        Check.That(startedSecond, "both factories invoked", "the second never started", "Both: capture an immediate throw");
        Check.Sequence(["remote", "setup"], mixed.InnerExceptions.Select(e => e.Message).Order(), "both failure paths", "Both: capture an immediate throw");
    }
}
