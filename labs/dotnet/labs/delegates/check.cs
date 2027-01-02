using Labs.Checks;

public static class Step1
{
    public static void Run()
    {
        var now = 1000L;
        Check.Equal(250L, Steps.Measure(() => now += 250, () => now), "the time of a step that moves the clock by 250", "Measure: read the clock before and after");
        var order = new List<string>();
        Steps.Measure(() => order.Add("step"), () => { order.Add("clock"); return 0; });
        Check.Sequence(["clock", "step", "clock"], order, "the order of the calls", "Measure");
    }
}

public static class Step2
{
    public static void Run()
    {
        var (users, orders) = (Steps.Names("user"), Steps.Names("order"));
        Check.Sequence(["user-1", "user-2", "order-1", "user-3"], [users(), users(), orders(), users()], "names from two generators", "Names: where does the counter live?");
        Check.Equal("user-1", Steps.Names("user")(), "the first name of a new generator", "Names: where does the counter live?");
    }
}

public static class Step3
{
    public static void Run()
    {
        var log = new List<string>();
        var all = Steps.Combine([() => log.Add("user"), () => log.Add("order"), () => log.Add("browser")]);
        Check.Equal(0, log.Count, "the number of cleanups that ran before the action was called", "Combine: return an action, do not run it");
        all();
        Check.Sequence(["browser", "order", "user"], log, "the order of the cleanups", "Combine: what was created last goes first");
        var nothing = Steps.Combine([]);
        Check.That(nothing is not null, "an action for an empty list", "null", "Combine: an empty multicast delegate is null");
        nothing!();
    }
}

public static class Step4
{
    public static void Run()
    {
        var log = new List<string>();
        Action all = () => log.Add("a");
        all += () => throw new TimeoutException("b");
        all += () => log.Add("c");
        all += () => throw new InvalidOperationException("d");
        var error = Check.Throws<AggregateException>(() => Steps.RunAll(all), "RunAll when two cleanups fail", "RunAll: collect the failures");
        Check.Sequence(["a", "c"], log, "the cleanups that finished", "RunAll: call each target on its own");
        Check.Sequence(["b", "d"], error.InnerExceptions.Select(e => e.Message), "the failures inside the AggregateException", "RunAll: keep every failure, in order");
        Steps.RunAll(() => log.Add("e"));
    }
}

public static class Step5
{
    public static void Run()
    {
        Func<string, bool> rules = s => s.Length > 2;
        rules += s => !s.Contains(' ');
        Check.Equal(false, Steps.Accepts(rules, "a"), "Accepts for a value that only the first rule refuses", "Accepts: a multicast delegate returns the answer of its last target");
        Check.Equal(false, Steps.Accepts(rules, "a b c"), "Accepts for a value that only the last rule refuses", "Accepts");
        Check.Equal(true, Steps.Accepts(rules, "abc"), "Accepts for a good value", "Accepts");
        Check.Equal(true, Steps.Accepts(null, ""), "Accepts without any rule", "Accepts: a delegate without targets is null");
    }
}

public static class Step6
{
    public static void Run()
    {
        var waits = new List<int>();
        var calls = 0;
        var answer = Steps.Retry(() => ++calls < 4 ? throw new TimeoutException() : "ok", e => e is TimeoutException, 5, waits.Add);
        Check.Equal(("ok", 4), (answer, calls), "the answer, and the number of calls when the fourth works", "Retry");
        Check.Sequence([100, 200, 400], waits, "the pauses", "Retry: each pause is twice as long as the one before");

        (calls, waits) = (0, []);
        Check.Throws<TimeoutException>(() => Steps.Retry<int>(() => { calls++; throw new TimeoutException(); }, _ => true, 3, waits.Add), "what the caller sees when every call fails", "Retry: the last failure");
        Check.Equal((3, 2), (calls, waits.Count), "calls and pauses when three attempts fail", "Retry: no pause after the last attempt");

        calls = 0;
        Check.Throws<InvalidOperationException>(() => Steps.Retry<int>(() => { calls++; throw new InvalidOperationException(); }, e => e is TimeoutException, 3, _ => { }), "what the caller sees for a failure that is not transient", "Retry: isTransient");
        Check.Equal(1, calls, "the number of calls for a failure that is not transient", "Retry: ask isTransient before the next attempt");
    }
}

public static class Step8
{
    public static void Run()
    {
        var log = new List<string>();
        var pipeline = new StepPipeline()
            .Use((name, rest) => { log.Add("start " + name); try { rest(); } finally { log.Add("end " + name); } })
            .Use((_, rest) => { try { rest(); } catch (Exception error) { log.Add("screenshot: " + error.Message); throw; } });
        pipeline.Run("login", () => log.Add("work"));
        Check.Sequence(["start login", "work", "end login"], log, "the log of a step that passes", "Run: the first wrapper is the outermost");
        log.Clear();
        Check.Throws<TimeoutException>(() => pipeline.Run("pay", () => throw new TimeoutException("slow")), "what the caller sees when the step fails", "Run");
        Check.Sequence(["start pay", "screenshot: slow", "end pay"], log, "the log of a step that fails", "Run: the order of the wrappers");

        log.Clear();
        new StepPipeline().Use((_, _) => log.Add("skipped")).Use((_, rest) => { log.Add("inner"); rest(); }).Run("x", () => log.Add("work"));
        Check.Sequence(["skipped"], log, "the log when the outer wrapper does not call the rest", "Run");

        log.Clear();
        new StepPipeline().Run("x", () => log.Add("work"));
        Check.Sequence(["work"], log, "the log of a pipeline without wrappers", "Run");

        log.Clear();
        var growing = new StepPipeline();
        growing.Use((_, rest) => { growing.Use((_, more) => { log.Add("late"); more(); }); rest(); });
        growing.Run("x", () => log.Add("work"));
        Check.Sequence(["work"], log, "the log when a wrapper is added during the run", "Run: which wrappers belong to this run?");
    }
}

public static class Step7
{
    public static void Run()
    {
        Func<string, string> checks = page => "title of " + page;
        checks += page => "3 links";
        Check.Sequence(["title of cart", "3 links"], Answers.Of(checks, "cart"), "the answers of two checks", "Answers.Of: one call returns the last answer only");
        var calls = 0;
        Func<string, string> audit = page => $"{page}-{++calls}";
        Check.Sequence(["cart-1", "cart-2"], Answers.Of(audit + audit, "cart"),
            "one result per registration, even for the same callback", "Answers.Of: preserve duplicate registrations");
        Check.Equal(2, calls, "calls for two subscriptions", "Answers.Of: each registration runs once");
        checks += page => throw new TimeoutException("no footer");
        checks += page => "ok";
        Check.Sequence(["title of pay", "3 links", "TimeoutException: no footer", "ok"], Answers.Of(checks, "pay"), "the answers when the third of four checks throws", "Answers.Of: the checks after a failure");
    }
}

public static class Step9
{
    public static void Run()
    {
        var times = new List<TimeSpan>();
        Check.Equal(42, Memory.Timed(() => { Thread.Sleep(30); return 42; }, times.Add), "the value of the work", "Timed");
        Check.Equal("ok", Memory.Timed(() => "ok", times.Add), "the value when the work returns a text", "Timed: the type of the value must stay open");
        Check.Equal(2, times.Count, "the number of reports", "Timed: call report once for each call");
        Check.That(times[0].TotalMilliseconds is >= 20 and < 5000, "about 30 ms for work that sleeps 30 ms", $"{times[0].TotalMilliseconds} ms", "Timed: measure around the work");
        Check.Throws<IOException>(() => Memory.Timed<int>(() => throw new IOException(), times.Add), "what the caller sees when the work throws", "Timed: let the exception continue");
        Check.Equal(3, times.Count, "the number of reports when the work throws", "Timed: report in every case");
    }
}
