using Microsoft.Playwright;

namespace WebUi;

public static class Sessions
{
    public static async Task<(string UserA, string UserB, string ThemeB)> IsolatedUsers(IBrowser browser, string baseUrl)
    {
        // lab:begin Sign in as "alice" in context A, then open a separate isolated context B and visit /session without signing in. Return Alice's user text and context B's user and theme text.
        await using var contextA = await browser.NewContextAsync();
        var pageA = await contextA.NewPageAsync();
        pageA.SetDefaultTimeout(3000);
        await pageA.GotoAsync(baseUrl + "/session");
        await pageA.GetByLabel("User").FillAsync("alice");
        await pageA.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();
        await Assertions.Expect(pageA.Locator("#who")).ToHaveTextAsync("alice");
        var userA = await pageA.Locator("#who").TextContentAsync() ?? "";

        await using var contextB = await browser.NewContextAsync();
        var pageB = await contextB.NewPageAsync();
        pageB.SetDefaultTimeout(3000);
        await pageB.GotoAsync(baseUrl + "/session");
        await Assertions.Expect(pageB.Locator("#who")).ToHaveTextAsync("anonymous");
        var userB = await pageB.Locator("#who").TextContentAsync() ?? "";
        var themeB = await pageB.Locator("#theme").TextContentAsync() ?? "";
        return (userA, userB, themeB);
        // lab:end
    }

    public static async Task<string> ReuseSession(IBrowser browser, string baseUrl)
    {
        // lab:begin Sign in once as "bob" in context 1, capture StorageStateAsync(), create context 2 with that StorageState, open /session, and return the signed-in user text.
        await using var context1 = await browser.NewContextAsync();
        var page1 = await context1.NewPageAsync();
        page1.SetDefaultTimeout(3000);
        await page1.GotoAsync(baseUrl + "/session");
        await page1.GetByLabel("User").FillAsync("bob");
        await page1.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();
        await Assertions.Expect(page1.Locator("#who")).ToHaveTextAsync("bob");
        var stateJson = await context1.StorageStateAsync();

        await using var context2 = await browser.NewContextAsync(new() { StorageState = stateJson });
        var page2 = await context2.NewPageAsync();
        page2.SetDefaultTimeout(3000);
        await page2.GotoAsync(baseUrl + "/session");
        await Assertions.Expect(page2.Locator("#who")).ToHaveTextAsync("bob");
        return await page2.Locator("#who").TextContentAsync() ?? "";
        // lab:end
    }
}
