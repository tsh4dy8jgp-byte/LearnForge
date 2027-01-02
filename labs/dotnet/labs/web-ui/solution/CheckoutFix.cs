using Microsoft.Playwright;

namespace WebUi;

/// <summary>
/// Repaired checkout helper with all 5 classic flaky-UI faults removed:
/// 1. Fresh isolated BrowserContext and IPage per call (no static shared page).
/// 2. Accessible role locator (no absolute XPath).
/// 3. No fixed Task.Delay sleep.
/// 4. Web-first retrying assertion (no single-shot TextContentAsync read before update).
/// 5. Errors propagate (no swallowed catch block).
/// </summary>
public static class CheckoutFix
{
    public static async Task<string> CheckoutAsync(IBrowser browser, string baseUrl)
    {
        // lab:begin Implement a clean checkout helper: fresh BrowserContext/IPage, GoTo baseUrl, click "Checkout" button by role, assert #checkout-state has text "confirmed" with Expect, return "confirmed", and never swallow errors.
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        page.SetDefaultTimeout(2500);

        await page.GotoAsync(baseUrl);
        await page.GetByRole(AriaRole.Button, new() { Name = "Checkout" }).ClickAsync();
        var state = page.Locator("#checkout-state");
        await Assertions.Expect(state).ToHaveTextAsync("confirmed");
        return await state.TextContentAsync() ?? "";
        // lab:end
    }
}
