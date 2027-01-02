using System.Net;
using Labs.Checks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Text;

/// <summary>A small server on this computer. Nothing here needs the internet.</summary>
public static class Server
{
    public static async Task With(Action<WebApplication> map, Func<HttpClient, Task> action, Func<HttpMessageHandler, HttpMessageHandler>? around = null)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.WebHost.ConfigureKestrel(o => o.Limits.MinResponseDataRate = null);
        await using var app = builder.Build();
        map(app);
        await app.StartAsync();
        HttpMessageHandler inner = new SocketsHttpHandler();
        using var http = new HttpClient(around?.Invoke(inner) ?? inner) { BaseAddress = new Uri(app.Urls.First()), Timeout = TimeSpan.FromSeconds(8) };
        try { await action(http); }
        finally { using var stop = new CancellationTokenSource(500); await app.StopAsync(stop.Token); }
    }
}

public static class Step1
{
    public static async Task Run()
    {
        var valid = "t2"; var given = 0; var seen = 0;
        var handler = new TokenHandler(_ => Task.FromResult("t" + ++given));
        await Server.With(app => app.MapGet("/files", (HttpContext c) => { seen++; return c.Request.Headers.Authorization == "Bearer " + valid ? Results.Ok() : Results.Unauthorized(); }), async http =>
        {
            Check.Equal(HttpStatusCode.OK, (await http.GetAsync("/files")).StatusCode, "the answer after the first token has run out (a new token)", "TokenHandler: ask again after 401");
            Check.Equal(HttpStatusCode.OK, (await http.GetAsync("/files")).StatusCode, "the next answer", "TokenHandler");
            Check.Equal(2, given, "how often a token was fetched for two requests", "TokenHandler: keep the token");
            valid = "none"; seen = 0;
            Check.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/files")).StatusCode, "the answer when a new token does not help", "TokenHandler");
            Check.Equal(2, seen, "the number of requests in this case", "TokenHandler: one more attempt, and not more");
        }, inner => { handler.InnerHandler = inner; return handler; });
    }
}

public static class Step2
{
    public static void Run()
    {
        Check.Equal("/files?owner=R%26D%20team&tag=a%2Bb", Files.SearchUri("R&D team", "a+b"), "the address for the owner \"R&D team\" and the tag \"a+b\"", "SearchUri: escape each value");
        Check.Equal("/files?owner=ana", Files.SearchUri("ana", null), "the address without a tag", "SearchUri");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        string name = "", type = "", text = "", field = "";
        await Server.With(app => app.MapPost("/files", async (HttpContext c) =>
        {
            if (!c.Request.HasFormContentType) return Results.StatusCode(415);
            var form = await c.Request.ReadFormAsync();
            if (form.Files.Count == 0) { name = ""; field = form.Keys.FirstOrDefault() ?? ""; return Results.Json(new { id = 0 }); }
            var file = form.Files[0];
            (name, type, field) = (file.FileName, file.ContentType, file.Name);
            text = await new StreamReader(file.OpenReadStream()).ReadToEndAsync();
            return Results.Json(new { id = 41 });
        }), async http =>
        {
            var id = await Files.Upload(http, "users.csv", new MemoryStream(Encoding.UTF8.GetBytes("ana;30")));
            Check.Equal("users.csv", name, "the name of the file that arrives", "Upload: the third argument of Add");
            Check.Equal("file", field, "the name of the field", "Upload");
            Check.Equal("text/csv", type, "the type of the file", "Upload: ContentType");
            Check.Equal("ana;30", text, "the content", "Upload");
            Check.Equal(41, id, "the id from the answer", "Upload");
        });
    }
}

public static class Step4
{
    public static async Task Run()
    {
        var wait = new TaskCompletionSource();
        await Server.With(app =>
        {
            app.MapGet("/good", () => Results.Text("new content"));
            app.MapGet("/broken", async (HttpContext c) => { c.Response.ContentLength = 1000; await c.Response.Body.WriteAsync(new byte[300]); await c.Response.Body.FlushAsync(); await Task.Delay(50); c.Abort(); });
            app.MapGet("/slow", async (HttpContext c) => { c.Response.ContentLength = 20; await c.Response.Body.WriteAsync(new byte[10]); await c.Response.Body.FlushAsync(); await wait.Task; await c.Response.Body.WriteAsync(new byte[10]); });
        }, async http =>
        {
            await Files.Download(http, "/good", "a.txt");
            Check.Equal("new content", File.ReadAllText("a.txt"), "the content of a good download", "Download");
            try { await Files.Download(http, "/broken", "b.txt"); Check.Fail("an exception when the connection breaks", "no exception", "Download"); } catch (Exception error) when (error is IOException or HttpRequestException) { }
            Check.That(!File.Exists("b.txt"), "no file with the final name after a broken download", "half a file", "Download: another name until it is complete");
            File.WriteAllText("c.txt", "old");
            try { await Files.Download(http, "/broken", "c.txt"); } catch (Exception error) when (error is IOException or HttpRequestException) { }
            Check.Equal("old", File.Exists("c.txt") ? File.ReadAllText("c.txt") : "nothing", "the older file after a broken download", "Download");
            var slow = Files.Download(http, "/slow", "d.txt");
            var started = false;
            for (var clock = System.Diagnostics.Stopwatch.StartNew(); clock.Elapsed < TimeSpan.FromSeconds(2) && !started;) { await Task.Delay(20); started = Directory.GetFiles(".", "d.txt*").Length > 0; }
            wait.SetResult();
            await slow;
            Check.That(started, "writing starts before the whole body has arrived", "everything is first held in memory", "Download: HttpCompletionOption");
        });
    }
}

public static class Step5
{
    private static string Name(string? header)
    {
        var response = new HttpResponseMessage { Content = new StringContent("") };
        if (header is not null) response.Content.Headers.TryAddWithoutValidation("Content-Disposition", header);
        return Files.SafeName(response);
    }
    public static void Run()
    {
        Check.Equal("report.pdf", Name("attachment; filename=\"report.pdf\""), "the name from the header", "SafeName");
        Check.Equal("start.cmd", Name("attachment; filename=\"../../start.cmd\""), "only the last part of ../../start.cmd", "SafeName");
        Check.Equal("start.cmd", Name("attachment; filename=\"..\\\\..\\\\start.cmd\""), "only the last part, with backslashes", "SafeName: also on Linux");
        Check.Equal("Übersicht.pdf", Name("attachment; filename=\"x.pdf\"; filename*=UTF-8''%C3%9Cbersicht.pdf"), "the name with special letters", "SafeName: FileNameStar first");
        Check.Equal("download", Name(null), "the name without a header", "SafeName");
        Check.Equal("download", Name("attachment; filename=\"folder/\""), "the name when nothing is left", "SafeName");
    }
}

public static class Step6
{
    public static async Task Run()
    {
        await Server.With(app => { app.MapGet("/ok", () => "fine"); app.MapGet("/files/7", () => Results.Text("quota exceeded " + new string('x', 5000), statusCode: 507)); }, async http =>
        {
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "secret-token");
            await Files.Check(await http.GetAsync("/ok"));
            var error = await Check.ThrowsAsync<HttpRequestException>(async () => await Files.Check(await http.GetAsync("/files/7")), "an answer with 507", "Check");
            foreach (var part in new[] { "GET", "/files/7", "507", "quota exceeded" }) Check.That(error.Message.Contains(part), $"a message with {part}", error.Message[..Math.Min(150, error.Message.Length)], "Check");
            Check.That(error.Message.Length < 500, "at most 200 characters of the body", $"a message with {error.Message.Length} characters", "Check");
            Check.That(!error.Message.Contains("secret-token"), "no token in the message", "the token is in it", "Check");
            Check.Equal(HttpStatusCode.InsufficientStorage, error.StatusCode, "the StatusCode of the exception", "Check: for filters such as when (e.StatusCode == ...)");
        });
    }
}

public static class Step7
{
    public static async Task Run()
    {
        var data = Enumerable.Range(0, 5000).Select(i => (byte)(i * 7)).ToArray();
        var fresh = data.Select(b => (byte)(b + 1)).ToArray();
        int requests = 0; var ranges = new List<string>(); var piece = 1000; var changed = false; var dead = false;
        await Server.With(app => app.MapGet("/big", async (HttpContext c) =>
        {
            requests++;
            var range = c.Request.Headers.Range.ToString(); ranges.Add(range);
            var (body, tag) = changed && requests > 1 ? (fresh, "\"v2\"") : (data, "\"v1\"");
            if (dead) { c.Abort(); return; }
            var from = range.Length > 0 && (c.Request.Headers.IfRange == tag || c.Request.Headers.IfRange.Count == 0) ? int.Parse(range["bytes=".Length..^1]) : 0;
            if (from >= body.Length) { c.Response.StatusCode = 416; return; }
            c.Response.Headers.ETag = tag;
            if (from > 0) { c.Response.StatusCode = 206; c.Response.Headers.ContentRange = $"bytes {from}-{body.Length - 1}/{body.Length}"; }
            c.Response.ContentLength = body.Length - from;
            var count = Math.Min(piece, body.Length - from);
            await c.Response.Body.WriteAsync(body.AsMemory(from, count)); await c.Response.Body.FlushAsync();
            if (from + count < body.Length) { await Task.Delay(60); c.Abort(); }
        }), async http =>
        {
            await Resume.Download(http, "/big", "big.bin");
            Check.That(File.ReadAllBytes("big.bin").SequenceEqual(data), "the whole file after four breaks", "another content", "Resume: append at the right place");
            Check.Equal(5, requests, "the number of requests for five pieces", "Resume: progress sets the count of failures back to 0");
            Check.Sequence(["", "bytes=1000-", "bytes=2000-", "bytes=3000-", "bytes=4000-"], ranges, "the ranges that are asked for", "Resume");
            (requests, changed, piece) = (0, true, 3000);
            try { await Resume.Download(http, "/big", "new.bin"); }
            catch (HttpRequestException error) { Check.Fail("only the new content of a file that has changed in between", error.Message, "Resume: If-Range, and what 200 means"); }
            Check.That(File.ReadAllBytes("new.bin").SequenceEqual(fresh), "only the new content of a file that has changed in between", "a mixture of old and new", "Resume: If-Range, and what 200 means");
            (requests, dead) = (0, true);
            try { await Resume.Download(http, "/big", "never.bin").WaitAsync(TimeSpan.FromSeconds(6)); Check.Fail("an exception", "none", "Resume"); } catch (Exception error) when (error is IOException or HttpRequestException or TimeoutException) { }
            Check.Equal(4, requests, "the number of requests until it gives up: one and three more without progress", "Resume");
            Check.That(!File.Exists("never.bin"), "no file with the final name", "there is one", "Resume");
        });
    }
}
