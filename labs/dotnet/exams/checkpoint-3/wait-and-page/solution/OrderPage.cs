public sealed class WaitTimeoutException(string message) : Exception(message);

public sealed class StaleHandleException(string message) : Exception(message);

public sealed record SimElement(string Selector, bool Visible, bool Enabled, bool StaleOnClick = false);

public interface ISimPage
{
    SimElement? Find(string selector);
    SimElement[] Locate(string selector);
}

public static class SimWait
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);

    public static async Task<SimElement> WaitClickableAsync(ISimPage page, string selector, TimeSpan budget, TimeProvider time)
    {
        // lab:begin Step 4: poll until visible and enabled; on timeout throw WaitTimeoutException naming selector and last observed state ('missing', 'hidden', 'disabled', or 'stale').
        // lab:give var found = page.Find(selector);
        // lab:give if (found is { Visible: true, Enabled: true }) return found;
        // lab:give await Task.CompletedTask;
        // lab:give throw new WaitTimeoutException("timed out");
        var start = time.GetTimestamp();
        var lastState = "missing";
        while (true)
        {
            SimElement? el;
            try
            {
                el = page.Find(selector);
                lastState = el switch
                {
                    null => "missing",
                    { Visible: false } => "hidden",
                    { Enabled: false } => "disabled",
                    { StaleOnClick: true } => "stale",
                    _ => "ready"
                };

                if (el is { Visible: true, Enabled: true, StaleOnClick: false })
                    return el;
            }
            catch (StaleHandleException)
            {
                lastState = "stale";
            }

            if (time.GetElapsedTime(start) >= budget)
                throw new WaitTimeoutException($"{selector} was {lastState} for {budget.TotalSeconds} s");

            await Task.Delay(PollInterval, time);
        }
        // lab:end
    }
}

public static class OrderPage
{
    // lab:begin Step 2: replace ambiguous selector so Locate matches exactly the Confirm button.
    // lab:give public static string ConfirmSelector = "button";
    public static string ConfirmSelector = "role=button[name='Confirm']";
    // lab:end

    public static Task<SimElement> WaitForConfirmAsync(ISimPage page, TimeSpan budget, TimeProvider time)
    {
        // lab:begin Step 1: poll instead of reading once.
        // lab:give var once = page.Find(ConfirmSelector);
        // lab:give if (once is null) throw new WaitTimeoutException($"{ConfirmSelector} missing");
        // lab:give return Task.FromResult(once);
        return SimWait.WaitClickableAsync(page, ConfirmSelector, budget, time);
        // lab:end
    }

    public static async Task<(SimElement Draft, SimElement Receipt)> WaitForDraftAndReceiptAsync(
        ISimPage page,
        TimeSpan totalBudget,
        TimeProvider time)
    {
        // lab:begin Step 3: share one deadline across both waits so the second wait only uses the remaining budget.
        // lab:give var d = await SimWait.WaitClickableAsync(page, "#draft", totalBudget, time);
        // lab:give var r = await SimWait.WaitClickableAsync(page, "#receipt", totalBudget, time);
        // lab:give return (d, r);
        var start = time.GetTimestamp();
        var draft = await SimWait.WaitClickableAsync(page, "#draft", totalBudget, time);
        var remaining = totalBudget - time.GetElapsedTime(start);
        if (remaining <= TimeSpan.Zero)
            throw new WaitTimeoutException("#receipt budget exhausted");
        var receipt = await SimWait.WaitClickableAsync(page, "#receipt", remaining, time);
        return (draft, receipt);
        // lab:end
    }
}
