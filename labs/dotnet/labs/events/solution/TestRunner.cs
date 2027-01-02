public sealed class TestFinishedEventArgs(string test, bool passed) : EventArgs
{
    public string Test { get; } = test;
    public bool Passed { get; } = passed;
}

public sealed class TestRunner
{
    public event EventHandler<TestFinishedEventArgs>? TestFinished;

    /// <summary>The number of subscribers. Only the class that declares an event can see them.</summary>
    public int Subscribers => TestFinished?.GetInvocationList().Length ?? 0;

    /// <summary>Tells every subscriber. Without subscribers nothing happens.</summary>
    public void Finish(string test, bool passed)
    {
        // lab:begin Step 1: raise TestFinished with this runner as the sender.
        TestFinished?.Invoke(this, new TestFinishedEventArgs(test, passed));
        // lab:end
    }

    /// <summary>Like Finish, but a subscriber that throws does not keep the others from being told. Returns the exceptions.</summary>
    public IReadOnlyList<Exception> FinishSafely(string test, bool passed)
    {
        // lab:begin Step 4: a broken reporter must not silence the others.
        var failures = new List<Exception>();
        var args = new TestFinishedEventArgs(test, passed);
        foreach (var subscriber in Delegate.EnumerateInvocationList(TestFinished))
        {
            try { subscriber(this, args); }
            catch (Exception failure) { failures.Add(failure); }
        }
        return failures;
        // lab:end
    }
}
