using Microsoft.Playwright;

namespace WebUi;

public static class Locators
{
    public static async Task<string> FillEmailAndSave(IPage page, string email)
    {
        // lab:begin Use accessible user-facing locators (GetByLabel for Email, GetByRole for Save email button and status output) to save the email and return the status text.
        await page.GetByLabel("Email").FillAsync(email);
        await page.GetByRole(AriaRole.Button, new() { Name = "Save email" }).ClickAsync();
        var status = page.GetByRole(AriaRole.Status);
        await Assertions.Expect(status).ToHaveTextAsync($"Saved: {email}");
        return await status.TextContentAsync() ?? "";
        // lab:end
    }

    public static async Task<string> RemoveCup(IPage page)
    {
        // lab:begin Disambiguate the two Remove buttons by filtering the table row containing "cup" (never .First), click its Remove button, and return the status text.
        var cupRow = page.GetByRole(AriaRole.Row).Filter(new() { HasText = "cup" });
        await cupRow.GetByRole(AriaRole.Button, new() { Name = "Remove" }).ClickAsync();
        var status = page.GetByRole(AriaRole.Status);
        await Assertions.Expect(status).ToHaveTextAsync("Removed: cup");
        return await status.TextContentAsync() ?? "";
        // lab:end
    }

    public static async Task WaitUntilPaid(IPage page)
    {
        // lab:begin Click the Pay now button, then use a web-first retrying assertion (Expect(page.Locator("#state")).ToHaveTextAsync("paid")) instead of reading TextContentAsync once.
        await page.GetByRole(AriaRole.Button, new() { Name = "Pay now" }).ClickAsync();
        await Assertions.Expect(page.Locator("#state")).ToHaveTextAsync("paid");
        // lab:end
    }
}
