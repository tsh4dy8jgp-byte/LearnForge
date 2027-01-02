using NUnit.Framework;

public static class Export
{
    public static bool Stopped;

    /// <summary>Never ends by itself.</summary>
    public static async Task Run(CancellationToken cancel)
    {
        try { await Task.Delay(Timeout.Infinite, cancel); }
        finally { Stopped = true; }
    }
}

public class LimitTests
{
    // lab:begin Step 6: a limit of 200 ms, and a token that arrives in the export.
    // lab:give [Test]
    // lab:give public async Task Exports() => await Export.Run(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(1));
    [Test, CancelAfter(200)]
    public async Task Exports(CancellationToken cancel) => await Export.Run(cancel);
    // lab:end
}
