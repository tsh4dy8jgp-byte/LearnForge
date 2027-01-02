using NUnit.Framework;

public static class Eventually
{
    /// <summary>Repeats the assertion until it passes. After the limit, the last failure is thrown with the number of attempts.</summary>
    public static async Task Passes(Action assertion, TimeSpan limit, TimeSpan pause, TimeProvider time)
    {
        // lab:begin Step 6: which exceptions are worth waiting for?
        // lab:give await Task.CompletedTask;
        // lab:give throw new NotImplementedException();
        var start = time.GetTimestamp();
        for (var attempts = 1; ; attempts++)
        {
            Exception last;
            try { assertion(); return; }
            catch (AssertionException error) { last = error; }
            if (time.GetElapsedTime(start) >= limit) throw new AssertionException($"{attempts} attempts in {limit.TotalSeconds} s: {last.Message}", last);
            await Task.Delay(pause, time);
        }
        // lab:end
    }
}
