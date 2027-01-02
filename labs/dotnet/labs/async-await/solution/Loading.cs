using System.Runtime.CompilerServices;

public sealed record Order(int Id, string State);

/// <summary>A real service, or a fake one in a test.</summary>
public interface IOrders
{
    Task<int> Create();
    Task Delete(int id);
}

public static class Loading
{
    /// <summary>"order 7: paid". The thread is free while the order is loaded.</summary>
    // lab:begin Step 1: make the method async, and await the order.
    // lab:give public static Task<string> Describe(Func<Task<Order>> load)
    // lab:give {
    // lab:give     throw new NotImplementedException();
    // lab:give }
    public static async Task<string> Describe(Func<Task<Order>> load)
    {
        var order = await load();
        return $"order {order.Id}: {order.State}";
    }
    // lab:end

    /// <summary>Loads all orders at the same time. The result has the order of the ids, whichever arrives first.</summary>
    public static Task<Order[]> All(int[] ids, Func<int, Task<Order>> load)
    {
        // lab:begin Step 2: start every load before you wait for the first.
        return Task.WhenAll(ids.Select(load));
        // lab:end
    }

    /// <summary>Like All, but with no more than atMost loads at any moment, because the test server is small.</summary>
    public static async Task<Order[]> Some(int[] ids, Func<int, Task<Order>> load, int atMost)
    {
        // lab:begin Step 3: a SemaphoreSlim hands out atMost permits.
        using var permits = new SemaphoreSlim(atMost);
        return await Task.WhenAll(ids.Select(async id =>
        {
            await permits.WaitAsync();
            try { return await load(id); }
            finally { permits.Release(); }
        }));
        // lab:end
    }

    /// <summary>Runs all cleanups at the same time, and returns the messages of all that failed, in the order of the list.</summary>
    public static async Task<string[]> Cleanup(IEnumerable<Func<Task>> cleanups)
    {
        // lab:begin Step 4: await shows only the first exception of Task.WhenAll.
        return (await Task.WhenAll(cleanups.Select(Message))).OfType<string>().ToArray();

        static async Task<string?> Message(Func<Task> cleanup)
        {
            try { await cleanup(); return null; }
            catch (Exception error) { return error.Message; }
        }
        // lab:end
    }

    /// <summary>
    /// Asks until the condition is true, with a pause after each "no". True as soon as it holds, false when the timeout is over.
    /// The condition is asked at least once, and one last time at the end. All waiting uses the clock.
    /// </summary>
    public static async Task<bool> Until(Func<Task<bool>> condition, TimeSpan timeout, TimeSpan pause, TimeProvider clock)
    {
        // lab:begin Step 5: Task.Delay takes a TimeProvider.
        var start = clock.GetTimestamp();
        while (true)
        {
            var last = clock.GetElapsedTime(start) >= timeout;
            if (await condition()) return true;
            if (last) return false;
            await Task.Delay(pause, clock);
        }
        // lab:end
    }

    /// <summary>All names from a service with pages 1, 2, 3 ... An empty page is the end. A page is loaded only when the caller needs it.</summary>
    public static async IAsyncEnumerable<string> Names(Func<int, CancellationToken, Task<string[]>> page, [EnumeratorCancellation] CancellationToken cancel = default)
    {
        // lab:begin Step 6: an async method can also use yield return.
        // lab:give await Task.CompletedTask;
        // lab:give if (page is not null) throw new NotImplementedException();
        // lab:give yield break;
        for (var number = 1; ; number++)
        {
            var names = await page(number, cancel);
            if (names.Length == 0) yield break;
            foreach (var name in names) yield return name;
        }
        // lab:end
    }
}
