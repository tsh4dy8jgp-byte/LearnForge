using Labs.Checks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;
using WebUi;

public static class BrowserHost
{
    public static async Task WithBrowser(Func<IBrowser, Task> action)
    {
        using var playwright = await Playwright.CreateAsync();
        IBrowser? browser = null;
        BrowserTypeLaunchOptions[] attempts =
        [
            new() { Channel = "chrome", Headless = true },
            new() { Channel = "msedge", Headless = true },
            new() { Headless = true }
        ];

        Exception? lastError = null;
        foreach (var options in attempts)
        {
            try
            {
                browser = await playwright.Chromium.LaunchAsync(options);
                break;
            }
            catch (Exception error)
            {
                lastError = error;
            }
        }

        if (browser is null)
            Check.Skip($"Install Google Chrome or Microsoft Edge to run the browser steps. ({lastError?.Message})");

        await using (browser)
        {
            await action(browser);
        }
    }
}

public static class ShopServer
{
    public sealed class Stats
    {
        public int LoginPosts;
    }

    public static async Task With(Func<string, Stats, Task> action)
    {
        var stats = new Stats();
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.WebHost.ConfigureKestrel(o => o.Limits.MinResponseDataRate = null);
        await using var app = builder.Build();

        app.MapGet("/", () => Results.Content("""
            <!doctype html>
            <html lang="en"><body>
              <h1>Mini Shop</h1>
              <label for="email">Email</label>
              <input id="email" type="email" />
              <button type="button" id="save-btn">Save email</button>
              <p id="saved-msg" role="status"></p>
              <script>
                document.getElementById('save-btn').addEventListener('click', () => {
                  const v = document.getElementById('email').value;
                  document.getElementById('saved-msg').textContent = 'Saved: ' + v;
                });
              </script>
            </body></html>
            """, "text/html"));

        app.MapGet("/cart", () => Results.Content("""
            <!doctype html>
            <html lang="en"><body>
              <h1>Cart</h1>
              <table>
                <tr data-item="plate"><td>plate</td><td><button type="button">Remove</button></td></tr>
                <tr data-item="cup"><td>cup</td><td><button type="button">Remove</button></td></tr>
              </table>
              <p id="removed" role="status"></p>
              <script>
                document.querySelectorAll('tr button').forEach(btn => {
                  btn.addEventListener('click', () => {
                    const row = btn.closest('tr');
                    const name = row.dataset.item;
                    row.remove();
                    document.getElementById('removed').textContent = 'Removed: ' + name;
                  });
                });
              </script>
            </body></html>
            """, "text/html"));

        app.MapGet("/pay", () => Results.Content("""
            <!doctype html>
            <html lang="en"><body>
              <h1>Checkout</h1>
              <button type="button" id="pay-btn">Pay now</button>
              <p id="state">pending</p>
              <script>
                document.getElementById('pay-btn').addEventListener('click', () => {
                  setTimeout(() => { document.getElementById('state').textContent = 'paid'; }, 250);
                });
              </script>
            </body></html>
            """, "text/html"));

        app.MapPost("/api/login", async (HttpContext ctx) =>
        {
            Interlocked.Increment(ref stats.LoginPosts);
            var body = await ctx.Request.ReadFromJsonAsync<Dictionary<string, string>>();
            var user = body is not null && body.TryGetValue("user", out var u) ? u : "";
            ctx.Response.Cookies.Append("shop_user", user, new CookieOptions { HttpOnly = true, Path = "/" });
            return Results.Json(new { user });
        });

        app.MapGet("/api/me", (HttpContext ctx) =>
        {
            if (ctx.Request.Cookies.TryGetValue("shop_user", out var user) && !string.IsNullOrEmpty(user))
                return Results.Json(new { user });
            return Results.Json(new { user = "anonymous" });
        });

        app.MapGet("/session", () => Results.Content("""
            <!doctype html>
            <html lang="en"><body>
              <h1>Session</h1>
              <label for="user">User</label>
              <input id="user" />
              <button type="button" id="sign-in">Sign in</button>
              <p>User: <span id="who">loading</span></p>
              <p>Theme: <span id="theme">none</span></p>
              <script>
                async function refresh() {
                  const res = await fetch('/api/me');
                  const data = await res.json();
                  document.getElementById('who').textContent = data.user;
                  document.getElementById('theme').textContent = localStorage.getItem('shop_theme') || 'none';
                }
                document.getElementById('sign-in').addEventListener('click', async () => {
                  const user = document.getElementById('user').value;
                  await fetch('/api/login', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ user })
                  });
                  localStorage.setItem('shop_theme', user);
                  await refresh();
                });
                refresh();
              </script>
            </body></html>
            """, "text/html"));

        app.MapGet("/api/price", () => Results.Json(new { price = "19.00" }));

        app.MapGet("/price", () => Results.Content("""
            <!doctype html>
            <html lang="en"><body>
              <h1>Price</h1>
              <p id="price-status">loading</p>
              <script>
                fetch('/api/price')
                  .then(r => r.ok ? r.json() : Promise.reject(r.status))
                  .then(d => document.getElementById('price-status').textContent = d.price)
                  .catch(() => document.getElementById('price-status').textContent = 'Price unavailable');
              </script>
            </body></html>
            """, "text/html"));

        app.MapGet("/api/receipt", (HttpContext ctx) =>
        {
            ctx.Response.Headers.ContentDisposition = "attachment; filename=\"receipt.txt\"";
            return Results.Text("ORDER-1042 TOTAL 19.00", "text/plain");
        });

        app.MapGet("/receipt", () => Results.Content("""
            <!doctype html>
            <html lang="en"><body>
              <h1>Receipt</h1>
              <a href="/api/receipt" download="receipt.txt">Download receipt</a>
            </body></html>
            """, "text/html"));

        app.MapGet("/challenge", (HttpContext ctx) =>
        {
            var wrapped = ctx.Request.Query["layout"] == "wrapped";
            var broken = ctx.Request.Query["broken"] == "1";
            var button = broken ? "<p>Checkout temporarily offline</p>" : "<button type=\"button\">Checkout</button>";
            var inner = wrapped ? $"<section><div>{button}</div></section>" : button;
            return Results.Content($$"""
                <!doctype html>
                <html lang="en"><body>
                  <main>{{inner}}<p id="checkout-state">idle</p></main>
                  <script>
                    const b = document.querySelector('button');
                    if (b) b.addEventListener('click', () => {
                      setTimeout(() => { document.getElementById('checkout-state').textContent = 'confirmed'; }, 250);
                    });
                  </script>
                </body></html>
                """, "text/html");
        });

        await app.StartAsync();
        try { await action(app.Urls.First(), stats); }
        finally { using var stop = new CancellationTokenSource(500); await app.StopAsync(stop.Token); }
    }
}

public static class Step1
{
    public static async Task Run()
    {
        await BrowserHost.WithBrowser(async browser =>
        {
            var src = Check.Source("Locators.cs");
            var start = src.IndexOf("FillEmailAndSave", StringComparison.Ordinal);
            var end = src.IndexOf("RemoveCup", StringComparison.Ordinal);
            var body = start >= 0 && end > start ? src[start..end] : src;
            Check.That(!body.Contains("#email") && !body.Contains("#save-btn") && !body.Contains("xpath="), "FillEmailAndSave avoids CSS IDs and XPath", "found brittle CSS ID or XPath locator", "Locators.FillEmailAndSave");
            Check.That(body.Contains("GetByLabel") && body.Contains("GetByRole"), "FillEmailAndSave uses GetByLabel and GetByRole", "missing accessible locators", "Locators.FillEmailAndSave");

            await ShopServer.With(async (url, _) =>
            {
                await using var context = await browser.NewContextAsync();
                var page = await context.NewPageAsync();
                page.SetDefaultTimeout(2500);
                await page.GotoAsync(url);
                var message = await Locators.FillEmailAndSave(page, "ana@example.test");
                Check.Equal("Saved: ana@example.test", message, "saved confirmation status", "Locators.FillEmailAndSave");
            });
        });
    }
}

public static class Step2
{
    public static async Task Run()
    {
        await BrowserHost.WithBrowser(async browser =>
        {
            await ShopServer.With(async (url, _) =>
            {
                await using var context = await browser.NewContextAsync();
                var page = await context.NewPageAsync();
                page.SetDefaultTimeout(2500);
                await page.GotoAsync(url + "/cart");
                var message = await Locators.RemoveCup(page);
                Check.Equal("Removed: cup", message, "removed the cup row, not plate", "Locators.RemoveCup");
                Check.Equal(1, await page.GetByRole(AriaRole.Row).Filter(new() { HasText = "plate" }).CountAsync(), "plate row remains after removing cup", "Locators.RemoveCup");
            });
        });
    }
}

public static class Step3
{
    public static async Task Run()
    {
        await BrowserHost.WithBrowser(async browser =>
        {
            await ShopServer.With(async (url, _) =>
            {
                await using var context = await browser.NewContextAsync();
                var page = await context.NewPageAsync();
                page.SetDefaultTimeout(2500);
                await page.GotoAsync(url + "/pay");
                await Locators.WaitUntilPaid(page);
                Check.Equal("paid", await page.Locator("#state").TextContentAsync(), "state eventually reaches paid using retrying Expect", "Locators.WaitUntilPaid");
            });
        });
    }
}

public static class Step4
{
    public static async Task Run()
    {
        await BrowserHost.WithBrowser(async browser =>
        {
            await ShopServer.With(async (url, _) =>
            {
                var (userA, userB, themeB) = await Sessions.IsolatedUsers(browser, url);
                Check.Equal("alice", userA, "context A signs in as alice", "Sessions.IsolatedUsers");
                Check.Equal("anonymous", userB, "context B does not inherit alice's cookie", "Sessions.IsolatedUsers");
                Check.Equal("none", themeB, "context B does not inherit alice's localStorage", "Sessions.IsolatedUsers");
            });
        });
    }
}

public static class Step5
{
    public static async Task Run()
    {
        await BrowserHost.WithBrowser(async browser =>
        {
            await ShopServer.With(async (url, stats) =>
            {
                var user = await Sessions.ReuseSession(browser, url);
                Check.Equal("bob", user, "second context opens signed in as bob via StorageState", "Sessions.ReuseSession");
                Check.Equal(1, stats.LoginPosts, "sign-in POST occurs exactly once across both contexts", "Sessions.ReuseSession");
            });
        });
    }
}

public static class Step6
{
    public static async Task Run()
    {
        await BrowserHost.WithBrowser(async browser =>
        {
            await ShopServer.With(async (url, _) =>
            {
                await using var context = await browser.NewContextAsync();
                var page = await context.NewPageAsync();
                page.SetDefaultTimeout(2500);
                var status = await NetworkAndFiles.ShowFallbackOn503(page, url);
                Check.Equal("Price unavailable", status, "fallback UI displayed when /api/price returns HTTP 503", "NetworkAndFiles.ShowFallbackOn503");
            });
        });
    }
}

public static class Step7
{
    public static async Task Run()
    {
        await BrowserHost.WithBrowser(async browser =>
        {
            var dir = Path.Combine(Path.GetTempPath(), "learnforge-trace-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var passTrace = Path.Combine(dir, "pass.zip");
                await using (var passCtx = await browser.NewContextAsync())
                {
                    await NetworkAndFiles.RunWithTraceOnFailureOnly(passCtx, passTrace, () => Task.CompletedTask);
                }
                Check.Equal(false, File.Exists(passTrace), "trace zip must not be kept when the test passes", "NetworkAndFiles.RunWithTraceOnFailureOnly");

                var failTrace = Path.Combine(dir, "fail.zip");
                await using (var failCtx = await browser.NewContextAsync())
                {
                    await Check.ThrowsAsync<InvalidOperationException>(
                        () => NetworkAndFiles.RunWithTraceOnFailureOnly(failCtx, failTrace, () => Task.FromException(new InvalidOperationException("boom"))),
                        "test failure exception propagates",
                        "NetworkAndFiles.RunWithTraceOnFailureOnly");
                }
                Check.Equal(true, File.Exists(failTrace) && new FileInfo(failTrace).Length > 0, "non-empty trace zip is saved when the test fails", "NetworkAndFiles.RunWithTraceOnFailureOnly");
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        });
    }
}

public static class Step8
{
    public static async Task Run()
    {
        await BrowserHost.WithBrowser(async browser =>
        {
            var dir = Path.Combine(Path.GetTempPath(), "learnforge-dl-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var savePath = Path.Combine(dir, "receipt.txt");
                await ShopServer.With(async (url, _) =>
                {
                    await using var context = await browser.NewContextAsync(new() { AcceptDownloads = true });
                    var page = await context.NewPageAsync();
                    page.SetDefaultTimeout(2500);
                    var content = await NetworkAndFiles.DownloadReceiptText(page, url, savePath);
                    Check.Equal("ORDER-1042 TOTAL 19.00", content.Trim(), "downloaded receipt file contents", "NetworkAndFiles.DownloadReceiptText");
                    Check.Equal(true, File.Exists(savePath), "receipt file saved to savePath", "NetworkAndFiles.DownloadReceiptText");
                });
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        });
    }
}

public static class Step9
{
    public static async Task Run()
    {
        await BrowserHost.WithBrowser(async browser =>
        {
            var src = Check.Source("CheckoutFix.cs");
            Check.That(!src.Contains("Task.Delay"), "no fixed Task.Delay sleep in CheckoutFix.cs", "found Task.Delay", "CheckoutFix.CheckoutAsync");
            Check.That(!src.Contains("static IPage"), "no static shared IPage in CheckoutFix.cs", "found static IPage", "CheckoutFix.CheckoutAsync");

            await ShopServer.With(async (url, _) =>
            {
                var normal = await CheckoutFix.CheckoutAsync(browser, url + "/challenge");
                Check.Equal("confirmed", normal, "normal checkout confirms", "CheckoutFix.CheckoutAsync");

                try
                {
                    var wrapped = await CheckoutFix.CheckoutAsync(browser, url + "/challenge?layout=wrapped");
                    Check.Equal("confirmed", wrapped, "wrapped layout checkout confirms without brittle XPath", "CheckoutFix.CheckoutAsync");
                }
                catch (TimeoutException)
                {
                    Check.Fail("wrapped layout checkout confirms without brittle XPath", "locator timed out (likely brittle XPath)", "CheckoutFix.CheckoutAsync");
                }

                var concurrent = await Task.WhenAll(
                    CheckoutFix.CheckoutAsync(browser, url + "/challenge"),
                    CheckoutFix.CheckoutAsync(browser, url + "/challenge"));
                Check.Sequence(["confirmed", "confirmed"], concurrent, "concurrent checkouts stay isolated", "CheckoutFix.CheckoutAsync");

                await Check.ThrowsAsync<TimeoutException>(
                    () => CheckoutFix.CheckoutAsync(browser, url + "/challenge?broken=1"),
                    "missing Checkout button must surface error instead of swallowing it",
                    "CheckoutFix.CheckoutAsync");
            });
        });
    }
}
