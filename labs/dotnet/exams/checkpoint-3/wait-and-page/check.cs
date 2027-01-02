using Labs.Checks;
using Microsoft.Extensions.Time.Testing;
using Check = Labs.Checks.Check;

public sealed class FakeSimPage(Func<string, SimElement?> find, Func<string, SimElement[]>? locate = null) : ISimPage
{
    public SimElement? Find(string selector) => find(selector);
    public SimElement[] Locate(string selector) => locate is null ? [] : locate(selector);
}

public static class Step1
{
    public static async Task Run()
    {
        var clock = new FakeTimeProvider();
        var calls = 0;
        var page = new FakeSimPage(selector =>
        {
            calls++;
            if (calls < 3) return null;
            if (calls == 3) return new(selector, Visible: true, Enabled: false);
            return new(selector, Visible: true, Enabled: true);
        });

        Task<SimElement> waitTask;
        try
        {
            waitTask = OrderPage.WaitForConfirmAsync(page, TimeSpan.FromSeconds(1), clock);
            for (var i = 0; i < 6 && !waitTask.IsCompleted; i++)
            {
                clock.Advance(TimeSpan.FromMilliseconds(50));
                await Task.Yield();
            }
        }
        catch (WaitTimeoutException ex)
        {
            Check.Fail("confirm button eventually becomes clickable", ex.Message, "OrderPage.WaitForConfirmAsync");
            return;
        }

        Check.That(waitTask.IsCompletedSuccessfully, "confirm button eventually becomes clickable", waitTask.Status.ToString(), "OrderPage.WaitForConfirmAsync");
        var result = await waitTask;
        Check.That(result.Visible && result.Enabled, "returned element is visible and enabled", result.ToString(), "OrderPage.WaitForConfirmAsync");
    }
}

public static class Step2
{
    public static void Run()
    {
        SimElement[] all =
        [
            new("button#cancel", true, true),
            new("button#confirm", true, true)
        ];

        var page = new FakeSimPage(
            _ => all[1],
            selector => selector switch
            {
                "button" => all,
                "role=button[name='Confirm']" or "#confirm" or "button#confirm" => [all[1]],
                _ => []
            });

        var matches = page.Locate(OrderPage.ConfirmSelector);
        Check.Equal(1, matches.Length, "ConfirmSelector matches exactly 1 element", "OrderPage.ConfirmSelector");
        Check.Equal("button#confirm", matches[0].Selector, "matched element is Confirm button", "OrderPage.ConfirmSelector");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        var clock = new FakeTimeProvider();
        var start = clock.GetTimestamp();
        var receiptChecked = false;
        var page = new FakeSimPage(selector =>
        {
            var elapsed = clock.GetElapsedTime(start);
            if (selector == "#draft")
                return elapsed >= TimeSpan.FromMilliseconds(700) ? new(selector, true, true) : null;
            if (selector == "#receipt")
            {
                receiptChecked = true;
                return elapsed >= TimeSpan.FromMilliseconds(1200) ? new(selector, true, true) : null;
            }
            return null;
        });

        var task = OrderPage.WaitForDraftAndReceiptAsync(page, TimeSpan.FromSeconds(1), clock);
        for (var i = 0; i < 35 && !task.IsCompleted; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(50));
            await Task.Yield();
        }

        Check.That(receiptChecked, "waits for #draft first and then checks #receipt", "never reached #receipt", "OrderPage.WaitForDraftAndReceiptAsync");
        Check.That(task.IsFaulted, "second wait must fail when shared total deadline (1s) expires at 1.2s", "succeeded past shared deadline", "OrderPage.WaitForDraftAndReceiptAsync");
        Check.That(task.Exception?.InnerException is WaitTimeoutException, "throws WaitTimeoutException on shared budget exhaustion", task.Exception?.InnerException?.GetType().Name ?? "none", "OrderPage.WaitForDraftAndReceiptAsync");
        Check.That(clock.GetElapsedTime(start) <= TimeSpan.FromMilliseconds(1100), "stops near the shared total deadline", clock.GetElapsedTime(start).ToString(), "OrderPage.WaitForDraftAndReceiptAsync");
    }
}

public static class Step4
{
    public static async Task Run()
    {
        var clock = new FakeTimeProvider();
        var states = new (string Name, Func<string, SimElement?> Probe)[]
        {
            ("missing", _ => null),
            ("hidden", s => new(s, false, true)),
            ("disabled", s => new(s, true, false)),
            ("stale", _ => throw new StaleHandleException("detached"))
        };

        foreach (var (name, probe) in states)
        {
            var task = SimWait.WaitClickableAsync(new FakeSimPage(probe), "#pay", TimeSpan.FromMilliseconds(150), clock);
            for (var i = 0; i < 6 && !task.IsCompleted; i++)
            {
                clock.Advance(TimeSpan.FromMilliseconds(50));
                await Task.Yield();
            }

            Check.That(task.IsFaulted && task.Exception?.InnerException is WaitTimeoutException, $"throws WaitTimeoutException for state {name}", task.Status.ToString(), "SimWait.WaitClickableAsync");
            var msg = task.Exception!.InnerException!.Message;
            Check.That(msg.Contains("#pay") && msg.Contains(name), $"timeout message names #pay and last observed state '{name}'", msg, "SimWait.WaitClickableAsync");
        }
    }
}
