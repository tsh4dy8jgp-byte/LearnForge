using Labs.Checks;
using Check = Labs.Checks.Check;

public static class Step2
{
    private static string Message(Action action) { try { action(); return "no exception"; } catch (PriceException error) { return error.Message; } }
    public static void Run()
    {
        int total = 4000, delivery = 490;
        Check.Equal("no exception", Message(() => PriceAssert.Equal(4490, total + delivery)), "the result for equal amounts", "PriceAssert.Equal");
        Check.Equal("total + delivery is 44.90, expected 44.00 (+90 cents)", Message(() => PriceAssert.Equal(4400, total + delivery)), "the message for 90 cents too much, with the text total + delivery", "PriceAssert.Equal");
        Check.Equal("total is 40.00, expected 40.05 (-5 cents)", Message(() => PriceAssert.Equal(4005, total)), "the message for 5 cents too few", "PriceAssert.Equal");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        var wrong = 0;
        using var together = new Barrier(6);
        ThreadPool.SetMinThreads(16, 16);
        await Task.WhenAll(Enumerable.Range(1, 6).Select(i => Task.Run(async () =>
        {
            together.SignalAndWait();
            Current.User = "user" + i;
            for (var n = 0; n < 3; n++) { await Task.Delay(20).ConfigureAwait(false); if (Current.User != "user" + i) Interlocked.Increment(ref wrong); }
        })));
        Check.That(wrong == 0, "the user of each test, also after an await", $"{wrong} of 18 looks found another one or nobody", "Current.User");
    }
}
