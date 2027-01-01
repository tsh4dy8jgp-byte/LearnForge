public interface INetwork
{
    /// <summary>Requests that are running now.</summary>
    int Open { get; }
    /// <summary>All requests that have ever started.</summary>
    int Started { get; }
}

/// <summary>
/// Settled(page, quiet, limit, time) ends when no request has been running for the whole time quiet.
/// - Look every 50 ms. A request that starts and ends between two looks counts too, and quiet begins again.
/// - Right at the start the page counts as quiet from this moment on, if nothing is running.
/// - The limit counts from the start. Then a WaitTimeoutException names the number of open requests: "not quiet after 4 s, 1 open request(s)".
/// </summary>
public static class Quiet
{
    public static async Task Settled(INetwork page, TimeSpan quiet, TimeSpan limit, TimeProvider time)
    {
        // lab:begin Challenge: fulfil the contract above.
        // lab:give await Task.CompletedTask;
        // lab:give throw new NotImplementedException();
        var start = time.GetTimestamp();
        var since = start;
        var seen = page.Started;
        while (true)
        {
            if (page.Open > 0 || page.Started != seen) (since, seen) = (time.GetTimestamp(), page.Started);
            else if (time.GetElapsedTime(since) >= quiet) return;
            if (time.GetElapsedTime(start) >= limit) throw new WaitTimeoutException($"not quiet after {limit.TotalSeconds} s, {page.Open} open request(s)");
            await Task.Delay(TimeSpan.FromMilliseconds(50), time);
        }
        // lab:end
    }
}
