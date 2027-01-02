// lab:begin Write Memory.PollUntilAsync<T>(probe, ready, timeout, interval, description, clock) polling on clock and throwing TimeoutException containing attempts and the last error message on timeout.
public static class Memory
{
    public static async Task<T> PollUntilAsync<T>(
        Func<Task<T>> probe,
        Func<T, bool> ready,
        TimeSpan timeout,
        TimeSpan interval,
        string description,
        TimeProvider clock)
    {
        var start = clock.GetTimestamp();
        var attempts = 0;
        Exception? lastError = null;
        while (true)
        {
            attempts++;
            try
            {
                var value = await probe();
                if (ready(value)) return value;
                lastError = null;
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                lastError = error;
            }
            if (clock.GetElapsedTime(start) >= timeout)
                throw new TimeoutException($"Timed out after {attempts} attempts waiting for {description}. Last error: {lastError?.Message ?? "none"}.");
            await Task.Delay(interval, clock);
        }
    }
}
// lab:end
