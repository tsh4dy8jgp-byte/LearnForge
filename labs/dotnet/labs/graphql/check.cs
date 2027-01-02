using System.Net;
using Labs.Checks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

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

public static class Graph1
{
    public static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement;
}

public static class Step1
{
    public static void Run()
    {
        var body = Graph1.Json(Graph.Body("Earl \"Grey\""));
        Check.That(body.TryGetProperty("query", out var query) && query.GetString()!.Contains("$name") && !query.GetString()!.Contains("Grey"), "a query that uses $name, and a name that stands only in variables", query.ToString(), "Body");
        Check.That(body.TryGetProperty("variables", out var variables) && variables.TryGetProperty("name", out var name) && name.GetString() == "Earl \"Grey\"", "the name in variables", variables.ToString(), "Body");
    }
}

public static class Step2
{
    public static void Run()
    {
        Check.Equal("tea", Graph.Data(Graph1.Json("""{"data":{"product":{"name":"tea"}}}""")).GetProperty("product").GetProperty("name").GetString(), "the data of a good answer", "Data");
        var error = Check.Throws<GraphException>(() => Graph.Data(Graph1.Json("""{"data":{"product":{"cents":null}},"errors":[{"message":"price service is down","path":["product","cents"]},{"message":"too slow","path":["lines",0,"tax"]}]}""")), "an answer with errors", "Data: look at errors");
        Check.That(error.Message.Contains("price service is down (product.cents)") && error.Message.Contains("too slow (lines.0.tax)"), "a message with every error and its path", error.Message, "Data");
        Check.Equal("not allowed", Check.Throws<GraphException>(() => Graph.Data(Graph1.Json("""{"errors":[{"message":"not allowed"}]}""")), "an answer without data", "Data").Message, "the message of an error without a path", "Data");
    }
}

public static class Step3
{
    public static void Run()
    {
        var (data, errors) = Graph.Partial(Graph1.Json("""{"data":{"product":{"name":"tea","cents":null}},"errors":[{"message":"price service is down","path":["product","cents"]}]}"""));
        Check.Equal("tea", data.GetProperty("product").GetProperty("name").GetString(), "the part that has arrived", "Partial");
        Check.Sequence(["price service is down (product.cents)"], errors, "the errors beside it", "Partial");
        Check.Sequence([], Graph.Partial(Graph1.Json("""{"data":{"product":null}}""")).Errors, "the errors of a good answer", "Partial");
        foreach (var nothing in new[] { """{"data":null,"errors":[{"message":"not allowed"}]}""", """{"errors":[{"message":"not allowed"}]}""" })
            Check.That(Check.Throws<GraphException>(() => Graph.Partial(Graph1.Json(nothing)), "an answer with no data at all", "Partial").Message.Contains("not allowed"), "the reason in the message", "another message", "Partial");
    }
}

public static class Step4
{
    public static async Task Run()
    {
        var requests = 0;
        await Server.With(app => app.MapPost("/graphql", async (HttpContext c) =>
        {
            requests++;
            var body = await c.Request.ReadFromJsonAsync<JsonElement>();
            var (query, variables) = (body.GetProperty("query").GetString()!, body.GetProperty("variables"));
            var data = new Dictionary<string, object>();
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(query, @"(?:(\w+)\s*:\s*)?\bproduct\s*\(\s*name\s*:\s*\$(\w+)\s*\)"))
                data[m.Groups[1].Success ? m.Groups[1].Value : "product"] = new { cents = variables.GetProperty(m.Groups[2].Value).GetString() == "tea" ? 450 : 620 };
            return Results.Json(new { data });
        }), async http =>
        {
            Check.Equal((450, 620), await Graph.ComparePrices(http, "tea", "coffee"), "the prices of tea and coffee", "ComparePrices: two aliases");
            Check.Equal(1, requests, "the number of requests", "ComparePrices");
        });
    }
}

public static class Step5
{
    public static async Task Run()
    {
        var stuck = false;
        await Server.With(app => app.MapPost("/graphql", async (HttpContext c) =>
        {
            var body = await c.Request.ReadFromJsonAsync<JsonElement>();
            var after = body.GetProperty("variables").TryGetProperty("after", out var a) && a.ValueKind == JsonValueKind.String ? int.Parse(a.GetString()!) : 0;
            var end = stuck ? 2 : Math.Min(after + 2, 5);
            return Results.Json(new { data = new { orders = new { nodes = Enumerable.Range(after + 1, Math.Max(0, end - after)).Select(id => new { id }), pageInfo = new { hasNextPage = stuck || end < 5, endCursor = end.ToString() } } } });
        }), async http =>
        {
            Check.Sequence([1, 2, 3, 4, 5], await Graph.AllOrders(http), "the orders of three pages", "AllOrders");
            stuck = true;
            await Check.ThrowsAsync<InvalidOperationException>(() => Graph.AllOrders(http), "a cursor that does not move", "AllOrders");
        });
    }
}

public static class Step6
{
    private static Schema With(params Field[] fields) => new(new() { ["Query"] = fields });
    private static void Same(string what, Schema before, Schema after, params string[] expected) => Check.Sequence(expected, SchemaDiff.Breaking(before, after), what, "Breaking");
    public static void Run()
    {
        Field product = new("product", "Product", [new("name", "String!")]);
        Same("the breaks of an unchanged schema", With(product), With(product));
        Same("the breaks when a field is added", With(product), With(product, new("orders", "[Order]", [])));
        Same("the breaks when a field is gone", With(product, new("tax", "Int", [])), With(product), "Query.tax: removed");
        Same("the breaks when a type is gone", new(new() { ["Query"] = [product], ["Tax"] = [] }), With(product), "Tax: removed");
        Same("the breaks when a result changes its type", With(product with { Type = "Int" }), With(product with { Type = "String" }), "Query.product: Int is now String");
        Same("the breaks when a result can no longer be null", With(product), With(product with { Type = "Product!" }));
        Same("the breaks when a result can now be null", With(product with { Type = "Product!" }), With(product), "Query.product: Product! is now Product");
        Same("the breaks when an argument becomes required", With(product with { Arguments = [new("name", "String")] }), With(product), "Query.product(name): String is now String!");
        Same("the breaks when an argument becomes optional", With(product), With(product with { Arguments = [new("name", "String")] }));
        Same("the breaks when an argument is gone", With(product), With(product with { Arguments = [] }), "Query.product(name): removed");
        Same("the breaks of a new required argument", With(product), With(product with { Arguments = [.. product.Arguments, new("shop", "ID!")] }), "Query.product(shop): new and required");
        Same("the breaks of a new argument that is optional or has a default", With(product), With(product with { Arguments = [.. product.Arguments, new("shop", "ID"), new("currency", "String!", HasDefault: true)] }));
    }
}

public static class Step7
{
    public static void Run()
    {
        var ok = Memory.EnsureNoErrors("""{"data":{"total":450},"errors":[]}""");
        Check.Equal(450, ok.GetProperty("total").GetInt32(), "data returned when errors is empty", "Memory.EnsureNoErrors: clone the element before disposing the document");
        var bad = Check.Throws<GraphException>(
            () => Memory.EnsureNoErrors("""{"data":{"price":null},"errors":[{"message":"down","path":["product","price"]}]}"""),
            "an HTTP 200 payload containing errors", "Memory.EnsureNoErrors");
        Check.That(bad.Message.Contains("down (product.price)"), "error message with path \"down (product.price)\"", bad.Message, "Memory.EnsureNoErrors");
    }
}
