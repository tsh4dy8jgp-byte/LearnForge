/// <summary>Counts results until it is disposed. The runner lives for the whole session, a dashboard for one page.</summary>
public sealed class Dashboard : IDisposable
{
    private readonly TestRunner runner;
    public int Passed { get; private set; }
    public int Failed { get; private set; }

    public Dashboard(TestRunner runner)
    {
        this.runner = runner;
        // lab:begin Step 2: subscribe here, and unsubscribe in Dispose.
        // lab:give
        runner.TestFinished += Count;
        // lab:end
    }

    // lab:begin Step 2: write the handler that counts.
    // lab:give
    private void Count(object? sender, TestFinishedEventArgs e)
    {
        if (e.Passed) Passed++; else Failed++;
    }
    // lab:end

    public void Dispose()
    {
        // lab:begin Step 2: unsubscribe.
        runner.TestFinished -= Count;
        // lab:end
    }
}

public static class Listeners
{
    /// <summary>Adds the names of failed tests to the list. The caller stops this by disposing the result.</summary>
    public static IDisposable CollectFailures(TestRunner runner, List<string> failures)
    {
        // lab:begin Step 3: -= needs the same delegate that += got.
        EventHandler<TestFinishedEventArgs> handler = (_, e) =>
        {
            if (!e.Passed) failures.Add(e.Test);
        };
        runner.TestFinished += handler;
        return new Subscription(() => runner.TestFinished -= handler);
        // lab:end
    }

    /// <summary>
    /// Starts the work and waits until the test with this name has finished. Returns false when the time is over.
    /// No handler is left behind, whatever happens.
    /// </summary>
    public static bool WaitFor(TestRunner runner, string test, Action start, TimeSpan limit)
    {
        // lab:begin Step 5: subscribe before you start, and wait for a signal instead of sleeping.
        using var finished = new ManualResetEventSlim();
        void Handler(object? sender, TestFinishedEventArgs e)
        {
            if (e.Test == test) finished.Set();
        }
        runner.TestFinished += Handler;
        try
        {
            start();
            return finished.Wait(limit);
        }
        finally { runner.TestFinished -= Handler; }
        // lab:end
    }
}

/// <summary>Runs an action once when it is disposed.</summary>
public sealed class Subscription(Action end) : IDisposable
{
    private Action? end = end;
    public void Dispose() => Interlocked.Exchange(ref end, null)?.Invoke();
}

/// <summary>Announces once that the environment is ready. Whoever subscribes later is told at once.</summary>
public sealed class Readiness
{
    private readonly Lock gate = new();
    private Action<string>? waiting;
    private string? address;

    // lab:begin Step 6: replace this field-like event by one with add and remove, so that late subscribers are told too.
    // lab:give public event Action<string>? Ready;
    public event Action<string> Ready
    {
        add
        {
            string? known;
            lock (gate)
            {
                known = address;
                if (known is null) waiting += value;
            }
            if (known is not null) value(known);
        }
        remove
        {
            lock (gate) waiting -= value;
        }
    }
    // lab:end

    public void Announce(string url)
    {
        // lab:begin Step 6: remember the address, and tell everybody who waits. A second call does nothing.
        Action<string>? now;
        lock (gate)
        {
            if (address is not null) return;
            (address, now, waiting) = (url, waiting, null);
        }
        now?.Invoke(url);
        // lab:end
    }
}
