using Labs.Checks;
using Microsoft.Extensions.Time.Testing;

public static class Clock
{
    /// <summary>Runs work on a clock that the check moves, and returns the seconds that it took on this clock.</summary>
    public static async Task<double> Run(FakeTimeProvider time, Func<Task> work, double most = 120)
    {
        var start = time.GetUtcNow();
        var task = Task.Run(work);
        for (var i = 1; !task.IsCompleted; i++)
        {
            await Task.Delay(1);
            if ((time.GetUtcNow() - start).TotalSeconds > most) Check.Fail($"an end within {most} seconds on the clock of the test", "it still waits", "the limit");
            if (i % 2 == 0 && !task.IsCompleted) time.Advance(TimeSpan.FromMilliseconds(50));
        }
        await task;
        return (time.GetUtcNow() - start).TotalSeconds;
    }
}

public static class Step1
{
    public static async Task Run()
    {
        var time = new FakeTimeProvider(); var asked = 0; var answer = "";
        var seconds = await Clock.Run(time, async () => answer = await Waiting.Until(() => Task.FromResult(++asked == 1 ? "ready" : null), TimeSpan.FromSeconds(5), "the page", time));
        Check.Equal(("ready", 1), (answer, asked), "the answer and the number of questions when the page is ready", "Until");
        Check.That(seconds < 0.1, "no pause when the page is ready at once", $"{seconds} s", "Until: ask first");
        asked = 0;
        seconds = await Clock.Run(time, () => Waiting.Until(() => Task.FromResult(++asked == 6 ? "ready" : null), TimeSpan.FromSeconds(5), "the page", time));
        Check.That(seconds is >= 0.45 and <= 1.0, "about 0.5 seconds for the sixth question", $"{seconds} s", "Until: a pause of 100 ms");
        var error = await Check.ThrowsAsync<WaitTimeoutException>(() => Clock.Run(time, () => Waiting.Until(() => Task.FromResult<string?>(null), TimeSpan.FromSeconds(3), "the receipt", time)), "a condition that is never true", "Until");
        Check.That(error.Message.Contains("the receipt") && error.Message.Contains('3'), "a message with the name of what was waited for, and the limit", error.Message, "Until");
    }
}

public static class Step2
{
    public static async Task Run()
    {
        var time = new FakeTimeProvider(); var browser = new Browser(time);
        browser.Show("#pay", visibleAfter: 1, enabledAfter: 2);
        var seconds = await Clock.Run(time, () => new Element(browser, "#pay", time).Click());
        Check.Sequence(["#pay"], browser.Clicks, "the clicks that had an effect", "Click: visible, and also enabled");
        Check.That(seconds is >= 1.9 and <= 2.6, "a click after about 2 seconds", $"{seconds} s", "Click");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        var time = new FakeTimeProvider(); var browser = new Browser(time);
        browser.Show("#pay", visibleAfter: 0.5, redraws: 2);
        await Clock.Run(time, () => new Element(browser, "#pay", time).Click());
        Check.Sequence(["#pay"], browser.Clicks, "the click after the page has drawn the button again", "Click");
    }
}

public static class Step4
{
    public static async Task Run()
    {
        var source = Check.Source("Pages.cs");
        foreach (var pause in new[] { "Thread.Sleep", "Task.Delay", "SpinWait" }) Check.That(!source.Contains(pause), "no pause in the pages", pause, "Pages.cs");
        foreach (var (slow, most) in new[] { (0.2, 2.0), (4.0, 9.0) })
        {
            var time = new FakeTimeProvider(); var browser = new Browser(time);
            browser.Show("#name"); browser.Show("#login", visibleAfter: slow); browser.Show("#orders-title", visibleAfter: slow * 2, text: "Orders");
            var title = "";
            var seconds = await Clock.Run(time, async () => title = (await new LoginPage(browser, time).SignIn("ana")).Title);
            Check.Equal("Orders", title, $"the title of the next page when it takes {slow * 2} s", "LoginPage.SignIn: wait for a sign of the next page");
            Check.That(seconds <= most, $"at most {most} seconds", $"{seconds} s", "Pages.cs");
        }
    }
}

public static class Step5
{
    public static async Task Run()
    {
        var time = new FakeTimeProvider(); var browser = new Browser(time);
        browser.Show("#spinner", goneAfter: 3.1);
        foreach (var second in new[] { 1, 2, 3 }) browser.Show(".row", visibleAfter: second);
        var rows = 0;
        await Clock.Run(time, async () => rows = await new OrdersPage(browser, time).Rows());
        Check.Equal(3, rows, "all rows, also the last one", "OrdersPage.Rows: which sign means that loading has ended?");
    }
}

public static class Step6
{
    public static async Task Run()
    {
        foreach (var (state, set) in new (string, Action<Browser>)[] { ("missing", _ => { }), ("hidden", b => b.Show("#pay", visibleAfter: 999)), ("disabled", b => b.Show("#pay", enabledAfter: 999)), ("drawn again", b => b.Show("#pay", redraws: 1000)) })
        {
            var time = new FakeTimeProvider(); var browser = new Browser(time); set(browser);
            var error = await Check.ThrowsAsync<WaitTimeoutException>(() => Clock.Run(time, () => new Element(browser, "#pay", time).Click()), $"a button that stays {state}", "Click");
            Check.Equal($"#pay was {state} for 5 s", error.Message, "the message with the selector and the last state", "Click");
        }
    }
}

public static class Step7
{
    private sealed class Page(FakeTimeProvider time, params (double From, double To)[] requests) : INetwork
    {
        private readonly DateTimeOffset start = time.GetUtcNow();
        private double Now => (time.GetUtcNow() - start).TotalSeconds;
        public int Open => requests.Count(r => r.From <= Now && Now < r.To);
        public int Started => requests.Count(r => r.From <= Now);
    }
    public static async Task Run()
    {
        foreach (var (requests, least, most, what) in new ((double, double)[], double, double, string)[] {
            ([], 0.45, 0.8, "a page without any request"),
            ([(0, 1), (1.3, 2)], 2.4, 2.9, "two waves with a short gap"),
            ([(0, 0.2), (0.43, 0.44)], 0.9, 1.3, "a short request between two looks") })
        {
            var time = new FakeTimeProvider();
            var page = new Page(time, requests);
            var seconds = await Clock.Run(time, () => Quiet.Settled(page, TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(10), time), most: 30);
            Check.That(seconds >= least && seconds <= most, $"an end between {least} and {most} s for {what}", $"{seconds} s", "Settled");
        }
        var clock = new FakeTimeProvider();
        var error = await Check.ThrowsAsync<WaitTimeoutException>(() => Clock.Run(clock, () => Quiet.Settled(new Page(clock, (0, 1000)), TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(4), clock), most: 20), "a page that never gets quiet, at the limit", "Settled: the limit counts from the start");
        Check.That(error.Message.Contains("1 open request"), "a message with the number of open requests: 1 open request", error.Message, "Settled");
    }
}

public static class Step8
{
    public static async Task Run()
    {
        var clock = new FakeTimeProvider();
        var calls = 0;
        var found = "";
        await Clock.Run(clock, async () =>
        {
            found = await Memory.PollUntilAsync(
                () => { if (++calls == 1) throw new IOException("still loading"); return Task.FromResult(calls == 3 ? "paid" : "open"); },
                s => s == "paid",
                TimeSpan.FromSeconds(2),
                TimeSpan.FromMilliseconds(200),
                "order status",
                clock);
        });
        Check.Equal("paid", found, "ready state after transient error and pending response", "Memory.PollUntilAsync");
        Check.Equal(3, calls, "number of poll attempts until ready", "Memory.PollUntilAsync");

        var failClock = new FakeTimeProvider();
        var timeout = await Check.ThrowsAsync<TimeoutException>(
            () => Clock.Run(failClock, () => Memory.PollUntilAsync<string>(
                () => throw new InvalidOperationException("gateway busy"),
                _ => true,
                TimeSpan.FromSeconds(1),
                TimeSpan.FromMilliseconds(250),
                "payment receipt",
                failClock)),
            "timeout when probe keeps throwing", "Memory.PollUntilAsync");
        Check.That(timeout.Message.Contains("gateway busy") && timeout.Message.Contains("attempts"), "timeout message with attempts and last error", timeout.Message, "Memory.PollUntilAsync");
    }
}
