/// <summary>Raises Received for every message.</summary>
public sealed class Feed
{
    public event Action<string>? Received;
    public void Publish(string message) => Received?.Invoke(message);
    public int Listeners => Received?.GetInvocationList().Length ?? 0;
}

public static class Faults
{
    /// <summary>Saves the items one after the other. The caller learns about a failure, and the items after it are not saved.</summary>
    public static async Task SaveAll(List<string> items, Func<string, Task> save)
    {
        // lab:begin Step 1: this lambda is an async void method, because ForEach takes an Action.
        // lab:give items.ForEach(async item => await save(item));
        // lab:give await Task.CompletedTask;
        foreach (var item in items) await save(item);
        // lab:end
    }

    /// <summary>The title in capitals. This method is called on a thread that runs everything, as in a desktop program.</summary>
    // lab:begin Step 2: Result blocks the only thread that could finish the work.
    // lab:give public static Task<string> Title(Func<Task<string>> load)
    // lab:give {
    // lab:give     var title = load().Result;
    // lab:give     return Task.FromResult(title.ToUpperInvariant());
    // lab:give }
    public static async Task<string> Title(Func<Task<string>> load) => (await load()).ToUpperInvariant();
    // lab:end

    /// <summary>Part of a library. Some callers are old: they block with Result on the only thread of their program. It must work for them too.</summary>
    public static async Task<string> ReadSetting(Func<Task<string>> read)
    {
        // lab:begin Step 3: after the await, this method wants to continue on the thread of its caller.
        // lab:give var text = await read();
        // lab:give return text.Trim();
        var text = await read().ConfigureAwait(false);
        return text.Trim();
        // lab:end
    }

    /// <summary>Reads one value and closes the connection.</summary>
    // lab:begin Step 4: when is the connection closed, and when has the value arrived?
    // lab:give public static Task<string> ReadOnce(Connection connection)
    // lab:give {
    // lab:give     using (connection)
    // lab:give         return connection.Read();
    // lab:give }
    public static async Task<string> ReadOnce(Connection connection)
    {
        using (connection)
            return await connection.Read();
    }
    // lab:end

    /// <summary>Asks until the answer is yes. Cancelling ends the question and the pause at once, with an OperationCanceledException.</summary>
    public static async Task Poll(Func<CancellationToken, Task<bool>> ask, TimeSpan pause, CancellationToken cancel)
    {
        // lab:begin Step 5: a token works only when it is passed on.
        // lab:give while (!await ask(default)) await Task.Delay(pause);
        while (!await ask(cancel)) await Task.Delay(pause, cancel);
        // lab:end
    }

    /// <summary>
    /// Runs the work with a limit. When the time is over, the work is cancelled, and the caller gets a TimeoutException.
    /// When the caller cancels, the work is cancelled too, and the caller gets an OperationCanceledException.
    /// </summary>
    public static async Task<T> WithLimit<T>(Func<CancellationToken, Task<T>> work, TimeSpan limit, CancellationToken cancel)
    {
        // lab:begin Step 6: link the token of the caller with one that cancels itself.
        using var both = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        both.CancelAfter(limit);
        try { return await work(both.Token); }
        catch (OperationCanceledException) when (both.IsCancellationRequested && !cancel.IsCancellationRequested)
        {
            throw new TimeoutException($"The work took longer than {limit.TotalSeconds} s.");
        }
        // lab:end
    }

    /// <summary>The next message that contains a text. Afterwards, also after a cancellation, nothing listens to the feed any more.</summary>
    public static async Task<string> Next(Feed feed, string text, CancellationToken cancel)
    {
        // lab:begin Step 7: a TaskCompletionSource turns an event into a task.
        var found = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Look(string message) { if (message.Contains(text)) found.TrySetResult(message); }
        feed.Received += Look;
        try { return await found.Task.WaitAsync(cancel); }
        finally { feed.Received -= Look; }
        // lab:end
    }
}

public sealed class Connection : IDisposable
{
    private bool closed;
    public async Task<string> Read()
    {
        await Task.Delay(30);
        ObjectDisposedException.ThrowIf(closed, this);
        return "42";
    }
    public void Dispose() => closed = true;
}
