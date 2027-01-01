public sealed class WaitTimeoutException(string message) : Exception(message);

/// <summary>The only place of the framework that pauses.</summary>
public static class Waiting
{
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(100);

    /// <summary>Asks until the answer is not null. what goes into the message: "the receipt did not happen within 3 s".</summary>
    public static async Task<T> Until<T>(Func<Task<T?>> question, TimeSpan limit, string what, TimeProvider time) where T : class
    {
        // lab:begin Step 1: ask, look at the clock, pause.
        // lab:give await Task.Delay(Pause, time);
        // lab:give throw new NotImplementedException();
        var start = time.GetTimestamp();
        while (true)
        {
            if (await question() is { } answer) return answer;
            if (time.GetElapsedTime(start) >= limit) throw new WaitTimeoutException($"{what} did not happen within {limit.TotalSeconds} s");
            await Task.Delay(Pause, time);
        }
        // lab:end
    }
}
