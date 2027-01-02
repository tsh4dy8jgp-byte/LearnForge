using System.Collections.Concurrent;
using Labs.Checks;

/// <summary>One thread that runs everything, as in a desktop program. Returns false when it is stuck.</summary>
public static class OneThread
{
    private sealed class Queue : SynchronizationContext
    {
        public readonly BlockingCollection<(SendOrPostCallback Work, object? State)> Items = [];
        public override void Post(SendOrPostCallback work, object? state) { try { Items.Add((work, state)); } catch (InvalidOperationException) { } }
    }

    public static async Task<bool> Run(Func<Task> action)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var queue = new Queue();
            SynchronizationContext.SetSynchronizationContext(queue);
            try
            {
                var task = action();
                task.ContinueWith(_ => queue.Items.CompleteAdding(), TaskScheduler.Default);
                foreach (var (work, state) in queue.Items.GetConsumingEnumerable()) work(state);
                task.GetAwaiter().GetResult();
                done.SetResult();
            }
            catch (Exception error) { done.SetException(error); }
        }) { IsBackground = true };
        thread.Start();
        if (await Task.WhenAny(done.Task, Task.Delay(3000)) != done.Task) return false;
        await done.Task;
        return true;
    }
}

public static class Step1
{
    public static async Task Run()
    {
        var saved = new List<string>();
        // Exceptions of async void methods would end the process. Here they are collected.
        var lost = new List<Exception>();
        SynchronizationContext.SetSynchronizationContext(new Collect(lost));
        async Task Save(string item) { await Task.Delay(20).ConfigureAwait(false); if (item == "bad") throw new IOException("disk full"); lock (saved) saved.Add(item); }
        var task = Faults.SaveAll(["a", "b"], Save);
        SynchronizationContext.SetSynchronizationContext(null);
        await task;
        Check.Sequence(["a", "b"], saved.Order().ToArray(), "what is saved when SaveAll has ended, in alphabetical order", "SaveAll: nobody waits for an async void method");
        saved.Clear();
        SynchronizationContext.SetSynchronizationContext(new Collect(lost));
        task = Faults.SaveAll(["a", "bad", "c"], Save);
        SynchronizationContext.SetSynchronizationContext(null);
        await Check.ThrowsAsync<IOException>(() => task, "saving an item that fails", "SaveAll: the caller must see the failure");
        Check.Sequence(["a"], saved.Order().ToArray(), "what is saved when the second item fails", "SaveAll: one after the other");
    }
    private sealed class Collect(List<Exception> lost) : SynchronizationContext
    {
        public override void Post(SendOrPostCallback work, object? state) => ThreadPool.QueueUserWorkItem(_ => { try { work(state); } catch (Exception error) { lock (lost) lost.Add(error); } });
    }
}

public static class Step2
{
    public static async Task Run()
    {
        var title = "";
        var ended = await OneThread.Run(async () => title = await Faults.Title(async () => { await Task.Delay(20); return "Basket"; }));
        Check.That(ended, "an answer on a program with one thread", "none: the thread waits for the title, and the title waits for the thread", "Title: await all the way");
        Check.Equal("BASKET", title, "the title", "Title");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        var text = "";
        var ended = await OneThread.Run(() => { text = Faults.ReadSetting(() => Task.Run(async () => { await Task.Delay(20); return " qa "; })).Result; return Task.CompletedTask; });
        Check.That(ended, "an answer for a caller that blocks its only thread", "none: ReadSetting waits for the thread that waits for it", "ReadSetting: ConfigureAwait");
        Check.Equal("qa", text, "the setting", "ReadSetting");
    }
}

public static class Step4
{
    public static async Task Run()
    {
        var connection = new Connection();
        string value;
        try { value = await Faults.ReadOnce(connection); }
        catch (ObjectDisposedException) { Check.Fail("the value 42", "ObjectDisposedException: the connection was closed before the value arrived", "ReadOnce: using ends when the method returns its task"); return; }
        Check.Equal("42", value, "the value", "ReadOnce");
        await Check.ThrowsAsync<ObjectDisposedException>(connection.Read, "reading again afterwards", "ReadOnce: the connection is closed at the end");
    }
}

public static class Step5
{
    public static async Task Run()
    {
        var asked = 0;
        await Faults.Poll(_ => Task.FromResult(++asked == 3), TimeSpan.FromMilliseconds(1), default);
        Check.Equal(3, asked, "the number of questions until the answer is yes", "Poll");
        foreach (var inPause in new[] { true, false })
        {
            using var cancel = new CancellationTokenSource(50);
            var poll = Faults.Poll(inPause ? _ => Task.FromResult(false) : async token => { await Task.Delay(60_000, token); return false; }, TimeSpan.FromMinutes(1), cancel.Token);
            Check.That(await Task.WhenAny(poll, Task.Delay(3000)) == poll, $"an end soon after a cancellation during the {(inPause ? "pause" : "question")}", "it still runs after 3 seconds", inPause ? "Poll: Task.Delay takes a token" : "Poll: give the token to ask");
            await Check.ThrowsAsync<OperationCanceledException>(() => poll, "a cancelled poll", "Poll");
        }
    }
}

public static class Step6
{
    public static async Task Run()
    {
        Check.Equal(5, await Faults.WithLimit(_ => Task.FromResult(5), TimeSpan.FromMinutes(1), default), "work that is fast enough", "WithLimit");
        var stopped = new TaskCompletionSource();
        async Task<int> Long(CancellationToken token)
        {
            try { await Task.Delay(60_000, token); return 1; }
            catch (OperationCanceledException) { stopped.TrySetResult(); throw; }
        }
        var late = Faults.WithLimit(Long, TimeSpan.FromMilliseconds(50), default);
        Check.That(await Task.WhenAny(late, Task.Delay(3000)) == late, "an end after the limit of 50 ms", "none after 3 seconds", "WithLimit: CancelAfter");
        await Check.ThrowsAsync<TimeoutException>(() => late, "work that takes too long", "WithLimit: tell a timeout from a cancellation");
        Check.That(await Task.WhenAny(stopped.Task, Task.Delay(1000)) == stopped.Task, "the work is stopped at the limit", "it goes on in the background", "WithLimit: the work needs the token");
        using var cancel = new CancellationTokenSource(50);
        stopped = new();
        var cancelled = Faults.WithLimit(Long, TimeSpan.FromMinutes(1), cancel.Token);
        Check.That(await Task.WhenAny(cancelled, Task.Delay(3000)) == cancelled, "an end after the caller cancels", "none after 3 seconds", "WithLimit: link both tokens");
        await Check.ThrowsAsync<OperationCanceledException>(() => cancelled, "work that the caller cancels", "WithLimit: only the limit is a timeout");
        await Check.ThrowsAsync<IOException>(() => Faults.WithLimit<int>(_ => throw new IOException("own"), TimeSpan.FromMinutes(1), default), "work that fails by itself", "WithLimit");
    }
}

public static class Step7
{
    public static async Task Run()
    {
        var feed = new Feed();
        var next = Faults.Next(feed, "paid", default);
        feed.Publish("order 1 created");
        Check.Equal(false, next.IsCompleted, "whether a message without the text ends the wait", "Next");
        // Two publishers have already captured the same subscriber before either invokes it.
        // Snapshot the supplied Feed fixture, including in workspaces created before this check.
        var received = typeof(Feed).GetField(nameof(Feed.Received),
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var queued = (Action<string>?)received?.GetValue(feed);
        Check.That(queued is not null, "a listener waiting for a matching event", "no subscriber", "Next: subscribe before waiting");
        queued!("order 1 paid");
        try { queued("order 2 paid"); }
        catch (InvalidOperationException error)
        {
            Check.Fail("a second queued match is harmless", error.GetType().Name, "Next: the first message may have completed the wait already");
        }
        Check.Equal("order 1 paid", await next.WaitAsync(TimeSpan.FromSeconds(3)), "the message, although a second one fits as well", "Next: TrySetResult");
        Check.Equal(0, feed.Listeners, "the listeners after the message", "Next: unsubscribe");
        using var cancel = new CancellationTokenSource();
        next = Faults.Next(feed, "never", cancel.Token);
        cancel.Cancel();
        Check.That(await Task.WhenAny(next, Task.Delay(3000)) == next, "an end after a cancellation", "none after 3 seconds", "Next: WaitAsync takes a token");
        await Check.ThrowsAsync<OperationCanceledException>(() => next, "a cancelled wait", "Next");
        Check.Equal(0, feed.Listeners, "the listeners after a cancellation", "Next: unsubscribe in finally");
    }
}

public static class Step9
{
    private static async Task<AggregateException?> Close(BackgroundJobs jobs)
    {
        var closing = jobs.DisposeAsync().AsTask();
        Check.That(await Task.WhenAny(closing, Task.Delay(4000)) == closing, "DisposeAsync ends when all jobs have ended", "it still waits after 4 seconds", "DisposeAsync: cancel the token before you wait");
        try { await closing; return null; } catch (AggregateException error) { return error; }
    }

    public static async Task Run()
    {
        var ended = false;
        var jobs = new BackgroundJobs();
        jobs.Start(async token => { try { await Task.Delay(60_000, token); } finally { await Task.Delay(100); ended = true; } });
        Check.Equal(null, (await Close(jobs))?.Message, "the failure of a job that was only cancelled", "DisposeAsync: a cancelled job did not fail");
        Check.Equal(true, ended, "whether the job had time to clean up", "DisposeAsync: wait for the jobs");
        Check.Throws<ObjectDisposedException>(() => jobs.Start(_ => Task.CompletedTask), "a job after the end", "Start");
        Check.Equal(null, (await Close(jobs))?.Message, "the failure of a second DisposeAsync", "DisposeAsync: twice");

        jobs = new BackgroundJobs();
        var otherStopped = new TaskCompletionSource();
        jobs.Start(async token => { try { await Task.Delay(60_000, token); } catch (OperationCanceledException) { otherStopped.SetResult(); throw; } });
        try { jobs.Start(_ => throw new IOException("log is gone")); }
        catch (IOException) { Check.Fail("Start returns although the job throws at once", "Start throws the exception of the job", "Start"); }
        Check.That(await Task.WhenAny(otherStopped.Task, Task.Delay(3000)) == otherStopped.Task, "the first failure stops the other jobs", "they go on", "BackgroundJobs: cancel after a failure");
        var error = await Close(jobs);
        Check.Sequence(["log is gone"], error?.InnerExceptions.Select(e => e.Message), "the failures of a job that fails and one that is stopped", "DisposeAsync: one AggregateException");

        jobs = new BackgroundJobs();
        var both = new Barrier(2);
        foreach (var name in new[] { "a", "b" }) jobs.Start(async _ => { await Task.Run(() => both.SignalAndWait(2000)); throw new InvalidOperationException(name); });
        await Task.Delay(300);
        Check.Sequence(["a", "b"], (await Close(jobs))?.InnerExceptions.Select(e => e.Message).Order(), "the failures of two jobs", "DisposeAsync: every failure, not only the first");

        jobs = new BackgroundJobs();
        jobs.Start(async _ => { using var own = new CancellationTokenSource(10); await Task.Delay(60_000, own.Token); });
        await Task.Delay(200);
        Check.Equal(1, (await Close(jobs))?.InnerExceptions.Count ?? 0, "the failures of a job that gave up because of its own timeout", "DisposeAsync: only a cancellation of your token is no failure");
    }
}

public static class Step8
{
    public static async Task Run()
    {
        var gate = new TaskCompletionSource<string>();
        // The tuple keeps Task.Run from waiting for the inner task.
        var calling = Task.Run(() => (Call: new Exporter((_, _) => gate.Task, _ => Task.CompletedTask).Export(["a"], default), Done: true));
        var returned = await Task.WhenAny(calling, Task.Delay(2000)) == calling;
        gate.SetResult("text");
        if (!returned) Check.Fail("a task at once, while the text is still loading", "the call did not return", "Export: what blocks the thread?");
        await (await calling).Call;

        var written = new List<string>();
        var count = await new Exporter((name, _) => Task.FromResult(name + "!"), async text => { await Task.Delay(30); lock (written) written.Add(text); }).Export(["a", "b"], default);
        Check.Equal((2, 2), (count, written.Count), "the count, and the texts written when Export has ended", "Save: nobody waits for it");
        await Check.ThrowsAsync<IOException>(() => new Exporter((name, _) => Task.FromResult(name), _ => throw new IOException("disk full")).Export(["a"], default), "a write that fails", "Save: who sees its exception?");

        using var stop = new CancellationTokenSource();
        var endless = new Exporter(async (_, cancel) => { await Task.Delay(3000, cancel); return ""; }, _ => Task.CompletedTask).Export(["a"], stop.Token);
        await stop.CancelAsync();
        if (await Task.WhenAny(endless, Task.Delay(1500)) != endless) Check.Fail("an end soon after the cancel", "it still loads", "Export: pass the token on");
        await Check.ThrowsAsync<OperationCanceledException>(() => endless, "an export that was cancelled", "Export");
    }
}

public static class Step10
{
    public static async Task Run()
    {
        var calls = 0;
        async Task<int> Work(int good) { await Task.Yield(); return ++calls == good ? calls : throw new IOException("call " + calls); }
        Check.Equal((3, 3), (await Memory.Retry(() => Work(3), 5), calls), "the value, and the number of calls when the third works", "Retry");
        calls = 0;
        var error = await Check.ThrowsAsync<IOException>(() => Memory.Retry(() => calls > 50 ? throw new InvalidOperationException("endless") : Work(99), 3), "an action that never works", "Retry: count the attempts, and keep the last exception itself");
        Check.Equal(("call 3", 3), (error.Message, calls), "the exception, and the number of calls with 3 attempts", "Retry: count the attempts");
        calls = 0;
        await Check.ThrowsAsync<OperationCanceledException>(() => Memory.Retry<int>(() =>
        {
            calls++;
            return Task.FromCanceled<int>(new CancellationToken(true));
        }, 3), "caller cancellation", "Retry: propagate cancellation");
        Check.Equal(1, calls, "one attempt after cancellation", "Retry: cancellation ends the operation");
        Check.Equal("ok", await Memory.Retry(() => Task.FromResult("ok"), 1), "the value of an action that returns a text", "Retry: the type must stay open");
    }
}
