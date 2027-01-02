/// <summary>Wraps an element, so that pages and tests never wait themselves.</summary>
public sealed class Element(Browser browser, string selector, TimeProvider time)
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

    public async Task Click()
    {
        // lab:begin Steps 2, 3 and 6: wait for the right state, search again when it is stale, and explain a failure.
        // lab:give browser.Find(selector)!.Click();
        // lab:give await Task.CompletedTask;
        var state = "missing";
        try
        {
            await Waiting.Until(() =>
            {
                var found = browser.Find(selector);
                state = found switch { null => "missing", { Visible: false } => "hidden", { Enabled: false } => "disabled", _ => "ready" };
                if (found is not { Visible: true, Enabled: true }) return Task.FromResult<string?>(null);
                try { found.Click(); return Task.FromResult<string?>("clicked"); }
                catch (StaleElementException) { state = "drawn again"; return Task.FromResult<string?>(null); }
            }, Limit, selector, time);
        }
        catch (WaitTimeoutException) { throw new WaitTimeoutException($"{selector} was {state} for {Limit.TotalSeconds} s"); }
        // lab:end
    }

    public Task<Handle> WaitUntilVisible() => Waiting.Until(() => Task.FromResult(browser.Find(selector) is { Visible: true } found ? found : null), TimeSpan.FromSeconds(10), $"{selector} visible", time);

    public Task IsGone() => Waiting.Until(() => Task.FromResult(browser.Find(selector) is null ? "gone" : null), TimeSpan.FromSeconds(10), $"{selector} gone", time);
}
