using Labs.Checks;

public static class Step1
{
    public static void Run()
    {
        var runner = new TestRunner();
        try { runner.Finish("login", true); }
        catch (NullReferenceException) { Check.Fail("nothing happens without subscribers", "NullReferenceException", "Finish: an event without subscribers is null"); }
        object? sender = null;
        TestFinishedEventArgs? args = null;
        runner.TestFinished += (s, e) => (sender, args) = (s, e);
        runner.Finish("login", true);
        Check.That(args is not null, "the subscriber is told", "it is not", "Finish");
        Check.Equal(("login", true), (args!.Test, args.Passed), "what the subscriber learns", "Finish: the arguments");
        Check.That(ReferenceEquals(runner, sender), "the runner as the sender", Check.Show(sender), "Finish: the first argument of the event");
    }
}

public static class Step2
{
    public static void Run()
    {
        var runner = new TestRunner();
        var dashboard = new Dashboard(runner);
        runner.Finish("a", true);
        runner.Finish("b", false);
        runner.Finish("c", true);
        Check.Equal((2, 1), (dashboard.Passed, dashboard.Failed), "passed and failed tests", "Dashboard: the handler");
        dashboard.Dispose();
        runner.Finish("d", true);
        Check.Equal(2, dashboard.Passed, "passed tests after Dispose", "Dashboard.Dispose");
        Check.Equal(0, runner.Subscribers, "the subscribers that the runner still holds", "Dashboard.Dispose: the event keeps the dashboard in memory until you unsubscribe");
    }
}

public static class Step3
{
    public static void Run()
    {
        var runner = new TestRunner();
        var failures = new List<string>();
        var subscription = Listeners.CollectFailures(runner, failures);
        runner.Finish("a", true);
        runner.Finish("b", false);
        Check.Sequence(["b"], failures, "the failures so far", "CollectFailures");
        subscription.Dispose();
        runner.Finish("c", false);
        Check.Sequence(["b"], failures, "the failures after Dispose", "CollectFailures: two lambdas with the same text are two different delegates");
    }
}

public static class Step4
{
    public static void Run()
    {
        var runner = new TestRunner();
        Check.Equal(0, runner.FinishSafely("x", true).Count, "the number of failures without subscribers", "FinishSafely");
        var told = new List<string>();
        runner.TestFinished += (_, e) => told.Add("first " + e.Test);
        runner.TestFinished += (_, _) => throw new IOException("disk full");
        runner.TestFinished += (_, e) => told.Add("third " + e.Test);
        var failures = runner.FinishSafely("login", true);
        Check.Sequence(["first login", "third login"], told, "the subscribers that were told", "FinishSafely: call each subscriber on its own");
        Check.Sequence(["disk full"], failures.Select(f => f.Message), "the failures that are returned", "FinishSafely");
    }
}

public static class Step5
{
    public static void Run()
    {
        var runner = new TestRunner();
        Check.Equal(true, Listeners.WaitFor(runner, "b", () => { runner.Finish("a", true); runner.Finish("b", true); }, TimeSpan.FromSeconds(5)), "WaitFor when the test finishes at once", "WaitFor: an event that is raised before you subscribe is lost");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Check.Equal(true, Listeners.WaitFor(runner, "slow", () => new Thread(() => { Thread.Sleep(200); runner.Finish("slow", true); }).Start(), TimeSpan.FromSeconds(10)), "WaitFor when the test finishes on another thread", "WaitFor");
        Check.That(clock.Elapsed.TotalSeconds < 5, "an answer soon after 0.2 seconds", $"{clock.Elapsed.TotalSeconds:0.0} seconds", "WaitFor: wait for a signal, not for the whole time");
        Check.Equal(false, Listeners.WaitFor(runner, "never", () => runner.Finish("other", true), TimeSpan.FromMilliseconds(100)), "WaitFor when only another test finishes", "WaitFor: the name of the test, and the limit");
        Check.Throws<TimeoutException>(() => Listeners.WaitFor(runner, "x", () => throw new TimeoutException(), TimeSpan.FromSeconds(1)), "what the caller sees when the start fails", "WaitFor");
        Check.Equal(0, runner.Subscribers, "the handlers that are left behind", "WaitFor: unsubscribe also after a failure and after the time limit");
    }
}

public static class Step6
{
    public static void Run()
    {
        var ready = new Readiness();
        var told = new List<string>();
        Action<string> leaves = url => told.Add("left " + url);
        ready.Ready += url => told.Add("early " + url);
        ready.Ready += leaves;
        ready.Ready -= leaves;
        ready.Announce("http://a");
        Check.Sequence(["early http://a"], told, "who is told by Announce", "Readiness: add and remove");
        ready.Ready += url => told.Add("late " + url);
        Check.Sequence(["early http://a", "late http://a"], told, "who is told after a late subscription", "Readiness: add has to look whether the address is already known");
        ready.Announce("http://b");
        Check.Equal(2, told.Count, "the number of messages after a second Announce", "Announce: only the first call counts");
    }
}

public static class Step7
{
    private sealed record Started(string Test);
    private record Finished(string Test);
    private sealed record Failed(string Test) : Finished(Test);

    public static void Run()
    {
        var bus = new EventBus();
        var log = new List<string>();
        Check.Equal(0, bus.Publish(new Started("a")), "the number of handlers that Publish called, without any", "Publish");
        void Second(Started e) => log.Add("2 " + e.Test);
        bus.Subscribe<Started>(e => log.Add("1 " + e.Test));
        var once = bus.Subscribe<Started>(Second);
        bus.Subscribe<Started>(Second);
        bus.Subscribe<Finished>(e => log.Add("finished " + e.Test));
        Check.Equal(3, bus.Publish(new Started("a")), "the number of handlers for Started", "Subscribe: the same handler twice counts twice");
        Check.Sequence(["1 a", "2 a", "2 a"], log, "the calls", "Publish: the order");
        once.Dispose();
        once.Dispose();
        Check.Equal(2, bus.Publish(new Started("b")), "the number of handlers after one of them was disposed twice", "Subscribe: Dispose removes one registration, not every equal handler");
        Check.Equal(0, bus.Publish(new Failed("c")), "the handlers for Failed, when only its base type Finished has one", "Publish: exactly the type T");

        bus = new EventBus();
        log.Clear();
        bus.Subscribe<Started>(_ => throw new TimeoutException("x"));
        bus.Subscribe<Started>(_ => log.Add("still told"));
        var error = Check.Throws<AggregateException>(() => bus.Publish(new Started("a")), "Publish when a handler throws", "Publish: failures");
        Check.Sequence(["still told"], log, "the handlers after the one that throws", "Publish: a handler that throws does not stop the others");
        Check.Equal(1, error.InnerExceptions.Count, "the number of failures in the AggregateException", "Publish: failures");

        bus = new EventBus();
        log.Clear();
        IDisposable? self = null;
        self = bus.Subscribe<Started>(_ => { log.Add("self"); self!.Dispose(); bus.Subscribe<Started>(_ => log.Add("new")); });
        bus.Subscribe<Started>(_ => log.Add("other"));
        bus.Publish(new Started("a"));
        Check.Sequence(["self", "other"], log, "the calls when a handler removes itself and adds another", "Publish: which handlers belong to this event?");
        bus.Publish(new Started("b"));
        Check.Sequence(["self", "other", "other", "new"], log, "the calls of both events", "Publish: later events see the change");

        var busy = new EventBus();
        Parallel.For(0, 2000, i => { using var subscription = busy.Subscribe<Started>(_ => { }); busy.Publish(new Started("p")); });
        Check.Equal(0, busy.Publish(new Started("end")), "the handlers left after 2000 parallel subscriptions were disposed", "Subscribe: protect the list from several threads");
        using var inside = busy.Subscribe<Started>(_ => { if (!Task.Run(() => busy.Publish(new Finished("x"))).Wait(2000)) throw new TimeoutException("the bus is locked while a handler runs"); });
        busy.Publish(new Started("nested"));
    }
}

public static class Step8
{
    public static void Run()
    {
        var signal = new Signal();
        signal.Raise("nobody listens");
        var heard = new List<string>();
        object? sender = null;
        void Listen(object? from, string text) { sender = from; heard.Add(text); }
        signal.Raised += Listen;
        signal.Raised += (_, text) => heard.Add(text + " again");
        signal.Raise("ready");
        Check.Sequence(["ready", "ready again"], heard, "what two subscribers heard", "Raise");
        Check.That(ReferenceEquals(signal, sender), "the signal as the sender", Check.Show(sender), "Raise: the first argument");
        signal.Raised -= Listen;
        signal.Raise("gone");
        Check.Sequence(["ready", "ready again", "gone again"], heard, "what was heard after one left", "Raised: it must be an event");
        Check.That(typeof(Signal).GetEvent("Raised") is not null, "an event, which only the class itself can raise", "a field or property", "Raised: the keyword event");
    }
}
