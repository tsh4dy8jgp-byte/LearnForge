using System.Net;
using System.Text;
using Labs.Checks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

/// <summary>A small shop on this computer. Nothing here needs the internet.</summary>
public static class Shop
{
    public static async Task With(Func<HttpClient, Uri, Task> action)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrelPort();
        await using var app = builder.Build();
        app.MapGet("/orders/{id:int}", (int id) => id switch
        {
            5 => Results.Json(new { id = 5, item = "tea", price = 4.5 }),
            13 => Results.StatusCode(500),
            _ => Results.NotFound(),
        });
        app.MapPost("/orders", async (HttpContext context) =>
        {
            var order = await context.Request.ReadFromJsonAsync<Dictionary<string, System.Text.Json.JsonElement>>();
            return order is not null && order.ContainsKey("item") ? Results.Created("/orders/6", null) : Results.BadRequest();
        });
        app.MapGet("/me", async (HttpContext context) =>
        {
            var header = context.Request.Headers.Authorization.ToString();
            await Task.Delay(30);
            return header.StartsWith("Bearer user-") ? Results.Text(header["Bearer ".Length..]) : Results.Unauthorized();
        });
        app.MapPost("/login", (HttpContext context) => { context.Response.Cookies.Append("session", "s1"); return Results.Ok(); });
        app.MapGet("/basket", (HttpContext context) =>
            context.Request.Headers["X-Api-Key"] != "lab-key" ? Results.StatusCode(403)
            : context.Request.Cookies["session"] != "s1" ? Results.Unauthorized() : Results.Ok());
        await app.StartAsync();
        var address = new Uri(app.Urls.First());
        using var http = new HttpClient { BaseAddress = address };
        await action(http, address);
        await app.StopAsync();
    }

    private static void ConfigureKestrelPort(this ConfigureWebHostBuilder host) =>
        Microsoft.AspNetCore.Hosting.HostingAbstractionsWebHostBuilderExtensions.UseUrls(host, "http://127.0.0.1:0");
}

public static class Step1
{
    public static Task Run() => Shop.With(async (http, _) =>
    {
        var client = new ShopClient(http);
        Check.Equal(200, await client.StatusOf("orders/5"), "the status of orders/5", "StatusOf");
        Check.Equal(404, await client.StatusOf("orders/99"), "the status of orders/99", "StatusOf");
        Check.Equal(500, await client.StatusOf("orders/13"), "the status of orders/13", "StatusOf");
    });
}

public static class Step2
{
    public static Task Run() => Shop.With(async (http, _) =>
    {
        var client = new ShopClient(http);
        Check.Equal(new Order(5, "tea", 4.5m), await client.Find(5), "Find(5)", "Find: reading the JSON");
        Check.Equal(null, await client.Find(99), "Find(99), which the server answers with 404", "Find: a missing order is a normal answer");
        await Check.ThrowsAsync<HttpRequestException>(() => client.Find(13), "Find(13), which the server answers with 500", "Find: an error of the server must not look like a missing order");
    });
}

public static class Step3
{
    public static Task Run() => Shop.With(async (http, _) =>
        Check.Equal("/orders/6", (await new ShopClient(http).Create(new NewOrder("cup", 8)))?.ToString(), "the address of the new order", "Create: where does a 201 answer say what was created?"));
}

public static class Step4
{
    public static void Run()
    {
        var header = ShopClient.Basic("ana", "päss:word");
        Check.Equal("Basic", header.Scheme, "the scheme", "Basic");
        string text;
        try { text = Encoding.UTF8.GetString(Convert.FromBase64String(header.Parameter ?? "")); }
        catch (FormatException) { text = header.Parameter + " (not Base64)"; }
        Check.Equal("ana:päss:word", text, "what the server reads after decoding", "Basic: user, colon, password, and the encoding of the text");
    }
}

public static class Step5
{
    public static Task Run() => Shop.With(async (http, _) =>
    {
        var client = new ShopClient(http);
        Check.Equal("user-1", await client.WhoAmI("user-1"), "WhoAmI(\"user-1\")", "WhoAmI: the header Authorization: Bearer TOKEN");
        var names = Enumerable.Range(1, 20).Select(i => "user-" + i).ToArray();
        var answers = await Task.WhenAll(names.Select(client.WhoAmI));
        Check.Sequence(names, answers, "twenty users at the same time", "WhoAmI: headers on the client are shared by all its requests");
        Check.That(http.DefaultRequestHeaders.Authorization is null, "no token left on the shared client", "DefaultRequestHeaders.Authorization is set", "WhoAmI: headers on the client are shared by all its requests");
    });
}

public static class Step6
{
    public static Task Run() => Shop.With(async (_, address) =>
    {
        using var client = ShopClient.WithSession(address);
        Check.Equal(401, (int)(await client.GetAsync("basket")).StatusCode, "the status of basket before the login, where 403 means a wrong API key", "WithSession: the header X-Api-Key");
        (await client.PostAsync("login", null)).EnsureSuccessStatusCode();
        Check.Equal(200, (int)(await client.GetAsync("basket")).StatusCode, "the status of basket after the login", "WithSession: does the client send the cookie back?");
        using var other = ShopClient.WithSession(address);
        Check.Equal(401, (int)(await other.GetAsync("basket")).StatusCode, "the status of basket for a second client that did not log in", "WithSession: each client needs a CookieContainer of its own");
    });
}

public static class Step7
{
    public static async Task Run()
    {
        var server = new FakeServer(HttpStatusCode.OK, """{ "id": 5, "item": "cup", "price": 8 }""");
        var client = new ShopClient(new HttpClient(server) { BaseAddress = new Uri("http://shop.test/") });
        Check.Equal(new Order(5, "cup", 8), await client.Find(5), "what the client reads from the fake server", "FakeServer.SendAsync: the content of the answer");
        Check.Sequence(["GET /orders/5"], server.Requests, "the requests that the fake server remembers", "FakeServer.SendAsync: Requests");
        var down = new ShopClient(new HttpClient(new FakeServer(HttpStatusCode.NotFound, "")) { BaseAddress = new Uri("http://shop.test/") });
        Check.Equal(null, await down.Find(1), "what the client returns when the fake server answers 404", "FakeServer.SendAsync: the status of the answer");
    }
}
