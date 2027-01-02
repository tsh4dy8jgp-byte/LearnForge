using Microsoft.Playwright;

namespace WebUi;

public static class NetworkAndFiles
{
    public static async Task<string> ShowFallbackOn503(IPage page, string baseUrl)
    {
        // lab:begin Intercept "**/api/price" with Page.RouteAsync to return HTTP 503, navigate to baseUrl + "/price", wait for "Price unavailable" in #price-status, and return it.
        await page.RouteAsync("**/api/price", async route =>
        {
            await route.FulfillAsync(new()
            {
                Status = 503,
                ContentType = "application/json",
                Body = """{"error":"down"}"""
            });
        });

        await page.GotoAsync(baseUrl + "/price");
        var status = page.Locator("#price-status");
        await Assertions.Expect(status).ToHaveTextAsync("Price unavailable");
        return await status.TextContentAsync() ?? "";
        // lab:end
    }

    public static async Task RunWithTraceOnFailureOnly(IBrowserContext context, string tracePath, Func<Task> test)
    {
        // lab:begin Start Playwright tracing with Screenshots and Snapshots. On success, stop tracing without keeping tracePath (delete if it already existed). On failure, stop tracing to tracePath and rethrow.
        await context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true });
        try
        {
            await test();
            await context.Tracing.StopAsync();
            if (File.Exists(tracePath)) File.Delete(tracePath);
        }
        catch
        {
            await context.Tracing.StopAsync(new() { Path = tracePath });
            throw;
        }
        // lab:end
    }

    public static async Task<string> DownloadReceiptText(IPage page, string baseUrl, string savePath)
    {
        // lab:begin Open baseUrl + "/receipt", trigger and await the download via RunAndWaitForDownloadAsync when clicking the "Download receipt" link, save it to savePath, and return its text.
        await page.GotoAsync(baseUrl + "/receipt");
        var download = await page.RunAndWaitForDownloadAsync(() =>
            page.GetByRole(AriaRole.Link, new() { Name = "Download receipt" }).ClickAsync());
        await download.SaveAsAsync(savePath);
        return await File.ReadAllTextAsync(savePath);
        // lab:end
    }
}
