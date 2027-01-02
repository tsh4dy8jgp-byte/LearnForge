// lab:begin Step 9, from memory: a class Memory with a generic method Timed(work, report). It returns the value of work, and reports the time also after a failure.
public static class Memory
{
    public static T Timed<T>(Func<T> work, Action<TimeSpan> report)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        try { return work(); }
        finally { report(clock.Elapsed); }
    }
}
// lab:end
