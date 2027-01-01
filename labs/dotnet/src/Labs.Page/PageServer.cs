using System.Net;
using Labs.Engine;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Labs.Page;

/// <summary>The browser page. It listens on this computer only, and hands out three fixed files and the contents of the labs.</summary>
public sealed class PageServer : IAsyncDisposable
{
    private static readonly Dictionary<string, (string File, string Type)> Assets = new()
    {
        ["/"] = ("index.html", "text/html; charset=utf-8"),
        ["/page.js"] = ("page.js", "text/javascript; charset=utf-8"),
        ["/page.css"] = ("page.css", "text/css; charset=utf-8"),
    };

    private readonly WebApplication app;
    private readonly LabDesk desk;
    private readonly SemaphoreSlim one = new(1);

    private PageServer(WebApplication app, LabDesk desk, string token) => (this.app, this.desk, Token) = (app, desk, token);

    public string Token { get; }
    public Uri Address { get; private set; } = null!;
    /// <summary>The token stands after the #, so the browser never sends it as part of an address.</summary>
    public string Link => $"{Address}#{Token}";

    public static async Task<PageServer> Start(Kit kit, int port = 0)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Listen(IPAddress.Loopback, port);
            options.AddServerHeader = false;
            options.Limits.MaxRequestBodySize = 4096;
        });
        var token = PageGuard.NewToken();
        var server = new PageServer(builder.Build(), new LabDesk(kit), token);
        server.Map(new PageGuard(token));
        await server.app.StartAsync();
        server.Address = new Uri(server.app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single() + "/");
        return server;
    }

    public async ValueTask DisposeAsync()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        try { await app.StopAsync(limit.Token); } catch (OperationCanceledException) { }
        await app.DisposeAsync();
    }

    private void Map(PageGuard guard)
    {
        app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = "default-src 'none'; script-src 'self'; style-src 'self'; connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
            headers.XContentTypeOptions = "nosniff";
            headers.CacheControl = "no-store";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Cross-Origin-Resource-Policy"] = "same-origin";
            try
            {
                if (guard.Refuse(context.Request) is { } refusal) await Problem(context, refusal.Status, refusal.Reason);
                else await next(context);
            }
            catch (LabException error) { await Problem(context, 409, error.Message); }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
        });
        foreach (var (path, asset) in Assets)
            app.MapGet(path, () => Results.Stream(typeof(PageServer).Assembly.GetManifestResourceStream(asset.File)!, asset.Type));

        app.MapGet("/api/labs", () => desk.Kit.All().Select(Row).ToArray());
        var lab = app.MapGroup("/api/labs/{name}");
        lab.MapGet("", (string name) => View(Find(name)));
        lab.MapPost("/start", (string name, CancellationToken cancel) => Alone(() => { desk.Start(Find(name)); return Task.FromResult(View(Find(name))); }, cancel));
        lab.MapPost("/reset", (string name, CancellationToken cancel) => Alone(() => { desk.Start(Find(name), again: true); return Task.FromResult(View(Find(name))); }, cancel));
        lab.MapPost("/check", (string name, bool? skipAhead, CancellationToken cancel) => Alone(async () =>
        {
            var saved = Workspace.Fingerprint(desk.Kit.WorkOf(Find(name)));
            var result = await desk.Check(Find(name), skipAhead ?? false, cancel);
            return new CheckAnswer(result, View(Find(name)) with { Saved = saved });
        }, cancel));
        lab.MapPost("/hint", (string name, CancellationToken cancel) => Alone(() => { desk.Hint(Find(name)); return Task.FromResult(View(Find(name))); }, cancel));
        lab.MapPost("/reason", (string name, ReasonText reason, CancellationToken cancel) => Alone(() => { desk.Explain(Find(name), reason.Text ?? "", reason.Step); return Task.FromResult(View(Find(name))); }, cancel));
        // Answers as soon as a file is saved, or after 20 seconds with the same value.
        lab.MapGet("/saved", async (string name, string? seen, CancellationToken cancel) =>
        {
            var folder = desk.Kit.WorkOf(Find(name));
            var now = seen;
            for (var i = 0; i < 80 && !app.Lifetime.ApplicationStopping.IsCancellationRequested; i++)
            {
                if (Directory.Exists(folder)) now = Workspace.Fingerprint(folder) ?? now;
                if (now != seen) break;
                await Task.Delay(250, cancel);
            }
            return new SavedAnswer(now);
        });
    }

    /// <summary>Only names of labs are accepted. They never become a path before they are found in the list.</summary>
    private Lab Find(string name) => desk.Kit.Find(name);

    private LabRow Row(Lab lab)
    {
        var progress = desk.Progress(lab);
        return new(lab.Name, lab.Definition.Title, lab.Definition.Minutes, lab.Definition.Refresher, desk.Started(lab), progress.Done, progress.Passed.Length, lab.Definition.Steps.Length);
    }

    private LabView View(Lab lab)
    {
        var steps = lab.Definition.Steps;
        var number = desk.Started(lab) ? desk.NextStep(lab) : null;
        var step = number is { } n ? steps[n - 1] : null;
        var used = number is { } m ? desk.Progress(lab).Hints.GetValueOrDefault(m) : 0;
        return new(Row(lab), steps.Select(s => s.Title).ToArray(), number, step?.Instruction, step?.Challenge ?? false,
            step is null ? null : Path.Combine(desk.Kit.WorkOf(lab), step.File), step?.Hints.Take(used).ToArray() ?? [], step?.Hints.Length ?? 0, null, desk.Reasons(lab));
    }

    private async Task<T> Alone<T>(Func<Task<T>> action, CancellationToken cancel)
    {
        await one.WaitAsync(cancel);
        try { return await action(); }
        finally { one.Release(); }
    }

    private static Task Problem(HttpContext context, int status, string reason)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new Refusal(reason));
    }
}
