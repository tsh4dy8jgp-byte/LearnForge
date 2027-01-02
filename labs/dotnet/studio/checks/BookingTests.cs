using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Playwright;
using NUnit.Framework;

public class BookingTests
{
    [Test]
    public void Charging()
    {
        int Fee(int total) => total >= (Environment.GetEnvironmentVariable("STUDIO_MUTANT") == "1" ? 51 : 50) ? 0 : 5;
        Assert.That(Fee(49), Is.EqualTo(5));
        Assert.That(Fee(50), Is.Zero, "The exact threshold must be free.");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task CompetingContexts(bool reverse)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(o => o.Listen(IPAddress.Loopback, 0));
        await using var app = builder.Build();
        var arrivals = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int count = 0;
        string? winner = null;
        int confirmations = 0;
        app.Use(async (ctx, next) =>
        {
            var auth = ctx.Request.Headers.Authorization.ToString();
            foreach (string name in new[] { "amber", "blue" })
                if (auth == "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(name + ":fixture")))
                {
                    ctx.Items["buyer"] = name;
                    await next();
                    return;
                }
            ctx.Response.StatusCode = 401;
            ctx.Response.Headers.WWWAuthenticate = "Basic realm=\"demo\"";
        });
        app.MapGet("/", () => Results.Content("""
            <main></main><output>pending</output>
            <script>
            const root = document.querySelector("main").attachShadow({mode:"open"});
            root.innerHTML = "<button>Reserve</button>";
            root.querySelector("button").onclick = async () => {
              const reply = await fetch("/seat", {method:"POST"});
              document.querySelector("output").textContent = await reply.text();
            }
            </script>
            """, "text/html"));
        app.MapPost("/seat", async (HttpContext ctx) =>
        {
            var user = (string)ctx.Items["buyer"]!;
            if (Interlocked.Increment(ref count) >= 2) arrivals.TrySetResult();
            await arrivals.Task.WaitAsync(TimeSpan.FromSeconds(12));
            var prior = Interlocked.CompareExchange(ref winner, user, null);
            if (prior == null) Interlocked.Increment(ref confirmations);
            return Results.Text(prior == null || prior == user ? user : "sold out");
        });
        await app.StartAsync();
        try
        {
            using var pw = await Playwright.CreateAsync();
            await using var browser = await pw.Chromium.LaunchAsync(new()
                { Channel = Environment.GetEnvironmentVariable("STUDIO_BROWSER") ?? "chrome", Headless = true });
            async Task<IPage> Open(string user, int width)
            {
                var context = await browser.NewContextAsync(new()
                {
                    HttpCredentials = new() { Username = user, Password = "fixture" },
                    ViewportSize = new() { Width = width, Height = 780 }
                });
                var page = await context.NewPageAsync();
                var response = await page.GotoAsync(app.Urls.Single());
                Assert.That(response!.Status, Is.EqualTo(200));
                return page;
            }
            var amber = await Open("amber", 390);
            var blue = await Open("blue", 1280);
            IPage[] pages = reverse ? [blue, amber] : [amber, blue];
            async Task Press(IPage page) => await page.GetByRole(AriaRole.Button, new() { Name = "Reserve" }).ClickAsync();
            await Task.WhenAll(pages.Select(Press));
            await Task.WhenAll(pages.Select(page => Assertions.Expect(page.Locator("output")).Not.ToHaveTextAsync("pending")));
            Assert.That(winner, Is.AnyOf("amber", "blue"));
            var good = winner == "amber" ? amber : blue;
            var rejected = winner == "amber" ? blue : amber;
            Assert.That(await good.Locator("output").TextContentAsync(), Is.EqualTo(winner));
            Assert.That(await rejected.Locator("output").TextContentAsync(), Is.EqualTo("sold out"));
            await good.RunAndWaitForResponseAsync(() => Press(good), r => r.Url.EndsWith("/seat"));
            Assert.That(count, Is.EqualTo(3));
            Assert.That(confirmations, Is.EqualTo(1));
        }
        finally { await app.StopAsync(); }
    }
}
