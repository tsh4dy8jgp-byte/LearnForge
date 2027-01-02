using Labs.Checks;

public static class Step1
{
    public static async Task Run()
    {
        var states = new Queue<string>(["open", "open", "paid", "open", "open"]);
        string state = await Wait.Until(async _ => { await Task.Yield(); return states.Dequeue(); }, s => s == "paid", attempts: 5, _ => Task.CompletedTask);
        Check.Equal(("paid", 2), (state, states.Count), "the value, and the values that were not read", "Until: stop at the first value that fits");
        int number = await Wait.Until(_ => Task.FromResult(7), n => n > 5, attempts: 1, _ => Task.CompletedTask);
        Check.Equal(7, number, "the value when a number is read", "Until: any type");
    }
}

public static class Step2
{
    public static async Task Run()
    {
        var log = new List<string>();
        var reads = 0;
        var error = await Check.ThrowsAsync<TimeoutException>(() => Wait.Until(_ => { log.Add("read"); return Task.FromResult("state " + ++reads); }, _ => false, attempts: 3, async _ => { await Task.Yield(); log.Add("pause"); }), "a condition that is never true", "Until: give up");
        Check.Sequence(["read", "pause", "read", "pause", "read"], log, "reads and pauses with 3 attempts", "Until: pause between two reads only");
        Check.That(error.Message.Contains("state 3"), "a message with the last value, state 3", error.Message, "Until: the message");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        var reads = 0;
        var value = await Wait.Until(async _ => { await Task.Yield(); return ++reads < 3 ? throw new HttpRequestException("503") : "up"; }, s => s == "up", 3, _ => Task.CompletedTask);
        Check.Equal(("up", 3), (value, reads), "the value, and the reads when the first two fail", "Until: HttpRequestException counts as an attempt");
        var error = await Check.ThrowsAsync<TimeoutException>(() => Wait.Until<string>(_ => throw new HttpRequestException("503"), _ => true, 2, _ => Task.CompletedTask), "a service that never answers", "Until: after the last attempt");
        Check.Equal("503", error.InnerException?.Message, "the message of the InnerException", "Until: keep the cause");
        reads = 0;
        await Check.ThrowsAsync<FormatException>(() => Wait.Until<string>(_ => { reads++; throw new FormatException(); }, _ => true, 3, _ => Task.CompletedTask), "a fault in the test itself", "Until: other exceptions reach the caller");
        Check.Equal(1, reads, "the reads after such a fault", "Until: other exceptions reach the caller at once");
    }
}

public static class Step4
{
    public static async Task Run()
    {
        using var stop = new CancellationTokenSource();
        var endless = Wait.Until(_ => Task.FromResult(0), _ => false, 5, cancel => Task.Delay(3000, cancel), stop.Token);
        await stop.CancelAsync();
        if (await Task.WhenAny(endless, Task.Delay(1500)) != endless) Check.Fail("an end soon after the cancel", "it still waits", "Until: pass the token to pause");
        await Check.ThrowsAsync<OperationCanceledException>(() => endless, "a wait that was cancelled", "Until");
        CancellationToken given = default;
        await Wait.Until(cancel => { given = cancel; return Task.FromResult(1); }, _ => true, 1, _ => Task.CompletedTask, new CancellationTokenSource().Token);
        Check.Equal(true, given.CanBeCanceled, "whether read gets the token of the caller", "Until: pass the token to read");
    }
}
