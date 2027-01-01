using System.Net;
using Labs.Checks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using PactNet;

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

public static class Contract
{
    public static async Task<JsonElement[]> Write(params Func<IPactBuilderV4, Task>[] parts)
    {
        var folder = Directory.CreateDirectory("pacts").FullName;
        foreach (var part in parts)
        {
            var pact = Pact.V4("shop", "stock-api", new PactConfig { PactDir = folder }).WithHttpInteractions();
            try { await part(pact); }
            catch (Exception error) when (error is PactNet.Exceptions.PactFailureException or HttpRequestException or JsonException or InvalidOperationException) { Check.Fail("the client can work with the answer that you have described, for GET /stock/tea and GET /stock/milk", "the request of the client does not fit the contract", "StockContract"); }
        }
        return JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "shop-stock-api.json"))).RootElement.GetProperty("interactions").EnumerateArray().ToArray();
    }
    public static string Path1(JsonElement interaction) => interaction.GetProperty("request").GetProperty("path").GetString()!;
}

public static class Step1
{
    public static async Task Run()
    {
        var tea = (await Contract.Write(StockContract.Tea)).Single();
        Check.Equal("pieces of tea", tea.GetProperty("description").GetString(), "the description", "StockContract.Tea");
        Check.Equal(12, tea.GetProperty("response").GetProperty("body").GetProperty("content").GetProperty("pieces").GetInt32(), "the example in the contract", "StockContract.Tea");
        var typed = tea.GetProperty("response").TryGetProperty("matchingRules", out var rules) && rules.TryGetProperty("body", out var body) && body.TryGetProperty("$.pieces", out var pieces) && pieces.GetProperty("matchers")[0].GetProperty("match").GetString() == "integer";
        Check.That(typed, "a contract that accepts any whole number of pieces", "it accepts only 12, or other types too", "StockContract.Tea");
    }
}

public static class Step2
{
    public static async Task Run()
    {
        var all = await Contract.Write(StockContract.Tea, StockContract.Milk);
        var milk = all.FirstOrDefault(i => Contract.Path1(i) == "/stock/milk");
        Check.That(all.Length == 2 && milk.ValueKind == JsonValueKind.Object && milk.GetProperty("response").GetProperty("status").GetInt32() == 404, "a second interaction: GET /stock/milk with status 404", $"{all.Length} interactions", "StockContract.Milk");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        var states = (await Contract.Write(StockContract.Tea, StockContract.Milk)).ToDictionary(Contract.Path1, i => i.TryGetProperty("providerStates", out var s) ? s[0].GetProperty("name").GetString() : "");
        Check.Equal("tea is in stock", states["/stock/tea"], "the state for tea", "StockContract.Tea");
        Check.Equal("milk is unknown", states["/stock/milk"], "the state for milk", "StockContract.Milk");
    }
}

public static class Step4
{
    public static async Task Run()
    {
        File.WriteAllText("agreed.json", """
            {"consumer":{"name":"shop"},"provider":{"name":"stock-api"},"interactions":[
             {"type":"Synchronous/HTTP","description":"pieces of tea","providerStates":[{"name":"tea is in stock"}],"request":{"method":"GET","path":"/stock/tea"},
              "response":{"status":200,"headers":{"Content-Type":["application/json"]},"body":{"content":{"pieces":12},"contentType":"application/json","encoded":false},"matchingRules":{"body":{"$.pieces":{"combine":"AND","matchers":[{"match":"integer"}]}}}}},
             {"type":"Synchronous/HTTP","description":"pieces of milk","providerStates":[{"name":"milk is unknown"}],"request":{"method":"GET","path":"/stock/milk"},"response":{"status":404}}],
             "metadata":{"pactSpecification":{"version":"4.0"}}}
            """);
        foreach (var (answer, keeps, what) in new (Func<int, object>, bool, string)[] { (p => new { pieces = p, shop = "Almaty" }, true, "a service with one more field"), (p => new { pieces = p.ToString() }, false, "a service that sends pieces as a text"), (p => new { amount = p }, false, "a service that renames pieces") })
        {
            var stock = new Dictionary<string, int>();
            await Server.With(app =>
            {
                app.MapGet("/stock/{item}", (string item) => stock.TryGetValue(item, out var pieces) ? Results.Json(answer(pieces)) : Results.NotFound());
                app.MapPost("/provider-states", async (HttpContext c) => { using var body = await JsonDocument.ParseAsync(c.Request.Body); stock.Clear(); if (body.RootElement.GetProperty("state").GetString() == "tea is in stock") stock["tea"] = 7; return Results.Ok(); });
            }, http => { Check.Equal(keeps, StockChecks.KeepsContract(http.BaseAddress!, new FileInfo("agreed.json")), $"KeepsContract for {what}", "KeepsContract"); return Task.CompletedTask; });
        }
        Check.Throws<FileNotFoundException>(() => StockChecks.KeepsContract(new Uri("http://127.0.0.1:9"), new FileInfo("nowhere.json")), "a missing contract file", "KeepsContract");
    }
}
