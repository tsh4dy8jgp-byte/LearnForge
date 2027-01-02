public static class Steps
{
    /// <summary>Runs the step and returns how long it took. clock returns the present time in milliseconds.</summary>
    public static long Measure(Action step, Func<long> clock)
    {
        // lab:begin Step 1: a test passes its own clock, so nothing has to wait.
        var start = clock();
        step();
        return clock() - start;
        // lab:end
    }

    /// <summary>A function that returns "user-1", then "user-2", and so on. Each generator counts for itself.</summary>
    public static Func<string> Names(string prefix)
    {
        // lab:begin Step 2: an anonymous method can keep a variable alive.
        var number = 0;
        return () => $"{prefix}-{++number}";
        // lab:end
    }

    /// <summary>One action that runs the cleanups in reverse order. No cleanups give an action that does nothing.</summary>
    public static Action Combine(IEnumerable<Action> cleanups)
    {
        // lab:begin Step 3: + joins delegates into a multicast delegate.
        Action all = () => { };
        foreach (var cleanup in cleanups.Reverse()) all += cleanup;
        return all;
        // lab:end
    }

    /// <summary>Runs every target, also when one throws. Then throws an AggregateException with all failures, in order.</summary>
    public static void RunAll(Action cleanup)
    {
        // lab:begin Step 4: cleanup() stops at the first target that throws.
        var failures = new List<Exception>();
        foreach (var target in Delegate.EnumerateInvocationList(cleanup))
        {
            try { target(); }
            catch (Exception failure) { failures.Add(failure); }
        }
        if (failures.Count > 0) throw new AggregateException(failures);
        // lab:end
    }

    /// <summary>true when every rule in the multicast delegate accepts the value. No rules accept everything.</summary>
    public static bool Accepts(Func<string, bool>? rules, string value)
    {
        // lab:begin Step 5: rules(value) gives only the last answer.
        foreach (var rule in Delegate.EnumerateInvocationList(rules))
            if (!rule(value)) return false;
        return true;
        // lab:end
    }

    /// <summary>
    /// Calls action up to attempts times. Waits 100, 200, 400 ... milliseconds between the calls, through wait.
    /// An exception that is not transient, or the last one, reaches the caller.
    /// </summary>
    public static T Retry<T>(Func<T> action, Func<Exception, bool> isTransient, int attempts, Action<int> wait)
    {
        // lab:begin Step 6: the caller decides what is transient, and how to wait.
        for (var attempt = 1; ; attempt++)
        {
            try { return action(); }
            catch (Exception error) when (attempt < attempts && isTransient(error)) { wait(100 << (attempt - 1)); }
        }
        // lab:end
    }
}
