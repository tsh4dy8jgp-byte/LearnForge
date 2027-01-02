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
            var pact = Pact.V4("shop", "price-api", new PactConfig { PactDir = folder }).WithHttpInteractions();
            try { await part(pact); }
            catch (Exception error) when (error is PactNet.Exceptions.PactFailureException or HttpRequestException or JsonException or InvalidOperationException) { Check.Fail("your client can work with the answer that you have described, for GET /prices/tea and GET /prices/milk", "the request of the client does not fit the contract", "PriceContract"); }
        }
        return JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "shop-price-api.json"))).RootElement.GetProperty("interactions").EnumerateArray().ToArray();
    }
}

public static class Step1
{
    public static async Task Run()
    {
        var only = (await Contract.Write(PriceContract.Tea)).Single();
        Check.Equal("/prices/tea", only.GetProperty("request").GetProperty("path").GetString(), "the path in the contract", "PriceContract.Tea");
        Check.Equal(200, only.GetProperty("response").GetProperty("status").GetInt32(), "the status in the contract", "PriceContract.Tea");
        Check.Equal(450, only.GetProperty("response").GetProperty("body").GetProperty("content").GetProperty("cents").GetInt32(), "the cents in the contract", "PriceContract.Tea");
    }
}

public static class Step2
{
    public static async Task Run()
    {
        var response = (await Contract.Write(PriceContract.Tea)).Single().GetProperty("response");
        var rule = response.TryGetProperty("matchingRules", out var rules) && rules.TryGetProperty("body", out var body) && body.TryGetProperty("$.cents", out var cents) ? cents.GetProperty("matchers")[0].GetProperty("match").GetString() : null;
        Check.That(rule is "integer", "a contract that accepts any whole number for cents", rule is null ? "it accepts only 450" : $"the rule is \"{rule}\"", "PriceContract.Tea: a matcher");
    }
}

public static class Step3
{
    public static async Task Run()
    {
        var all = await Contract.Write(PriceContract.Tea, PriceContract.Milk);
        Check.Equal(2, all.Length, "the number of interactions in the contract", "PriceContract.Milk: a description of its own");
        var milk = all.FirstOrDefault(i => i.GetProperty("request").GetProperty("path").GetString() == "/prices/milk");
        Check.That(milk.ValueKind == JsonValueKind.Object && milk.GetProperty("response").GetProperty("status").GetInt32() == 404, "GET /prices/milk with status 404 in the contract", "another path or status", "PriceContract.Milk");
    }
}

public static class Step4
{
    public static async Task Run()
    {
        var states = (await Contract.Write(PriceContract.Tea, PriceContract.Milk)).ToDictionary(i => i.GetProperty("request").GetProperty("path").GetString()!, i => i.TryGetProperty("providerStates", out var s) ? string.Join(",", s.EnumerateArray().Select(x => x.GetProperty("name").GetString())) : "");
        Check.Equal("tea costs 450", states["/prices/tea"], "the state for tea", "PriceContract.Tea: Given");
        Check.Equal("there is no milk", states["/prices/milk"], "the state for milk: there is no milk", "PriceContract.Milk: Given");
    }
}

public static class Agreed
{
    /// <summary>The contract that both teams have agreed on. It does not depend on the steps before.</summary>
    public static FileInfo File()
    {
        System.IO.File.WriteAllText("agreed.json", """
            {"consumer":{"name":"shop"},"provider":{"name":"price-api"},"interactions":[
             {"type":"Synchronous/HTTP","description":"a price for tea","providerStates":[{"name":"tea costs 450"}],"request":{"method":"GET","path":"/prices/tea"},
              "response":{"status":200,"headers":{"Content-Type":["application/json"]},"body":{"content":{"cents":450},"contentType":"application/json","encoded":false},"matchingRules":{"body":{"$.cents":{"combine":"AND","matchers":[{"match":"integer"}]}}}}},
             {"type":"Synchronous/HTTP","description":"no price for milk","providerStates":[{"name":"there is no milk"}],"request":{"method":"GET","path":"/prices/milk"},"response":{"status":404}}],
             "metadata":{"pactSpecification":{"version":"4.0"}}}
            """);
        return new("agreed.json");
    }

    public static Task With(Action<WebApplication, Dictionary<string, int>> version, Func<Uri, Task> action) => Server.With(app =>
    {
        var prices = new Dictionary<string, int>();
        PriceApi.States(app, prices);
        version(app, prices);
    }, http => action(http.BaseAddress!));
}

public static class Step5
{
    public static Task Run() => Agreed.With(PriceApi.Version1, service =>
    {
        try { PriceApiChecks.Verify(service, Agreed.File()); }
        catch (PactNet.Exceptions.PactVerificationFailedException) { Check.Fail("a green result for a service that keeps the contract", "the verification fails", "Verify: does the service get the states?"); }
        return Agreed.With(PriceApi.Version3, broken =>
        {
            Check.Throws<PactNet.Exceptions.PactVerificationFailedException>(() => PriceApiChecks.Verify(broken, Agreed.File()), "a service that does not keep the contract", "Verify");
            return Task.CompletedTask;
        });
    });
}

public static class Step6
{
    public static async Task Run()
    {
        foreach (var (version, safe, what) in new[] { ((Action<WebApplication, Dictionary<string, int>>)PriceApi.Version2, true, "version 2, which adds a field"), (PriceApi.Version3, false, "version 3, which renames cents"), (PriceApi.Version4, false, "version 4, which sends cents as a text") })
            await Agreed.With(version, service => { Check.Equal(safe, PriceApiChecks.SafeToRelease(service, Agreed.File()), $"SafeToRelease for {what}", "SafeToRelease"); return Task.CompletedTask; });
        await Agreed.With(PriceApi.Version1, service =>
        {
            try { PriceApiChecks.SafeToRelease(service, new FileInfo("nowhere.json")); }
            catch (Exception) { return Task.CompletedTask; }
            Check.Fail("an exception for a contract file that is missing", "an answer, as if the contract had been checked", "SafeToRelease");
            return Task.CompletedTask;
        });
    }
}

public static class Step7
{
    public static async Task Run()
    {
        await Server.With(app => PriceApi.Version2(app, new() { ["tea"] = 480 }), async http =>
        {
            var client = new PriceClient(http);
            try { Check.Equal<int?>(480, await client.Cents("tea"), "the price in an extended response", "PriceClient.Cents"); }
            catch (JsonException) { Check.Fail("extra fields accepted", "the client rejected currency or item", "PriceClient: constrain the fields you consume"); }
            Check.Equal<int?>(null, await client.Cents("milk"), "a missing product", "PriceClient: preserve 404 handling");
        });
        foreach (var version in new Action<WebApplication, Dictionary<string, int>>[] { PriceApi.Version3, PriceApi.Version4 })
            await Server.With(app => version(app, new() { ["tea"] = 480 }), async http =>
            {
                await Check.ThrowsAsync<JsonException>(() => new PriceClient(http).Cents("tea"),
                    "a missing or quoted price", "PriceClient: enforce the required field and its type");
            });
    }
}

public static class Step8
{
    public static void Run()
    {
        ContractResult[] contracts = [new("shop", "5", "price-api", "1", true), new("shop", "6", "price-api", "1", false), new("shop", "6", "price-api", "2", true), new("app", "3", "price-api", "1", true), new("price-api", "2", "tax", "9", true)];
        Dictionary<string, string> running = new() { ["shop"] = "5", ["price-api"] = "1", ["app"] = "3", ["tax"] = "9" };
        Check.Sequence([], Release.MayDeploy("shop", "5", contracts, running), "the reasons against the version that runs already", "MayDeploy");
        Check.Sequence(["shop 6 and price-api 1: broken"], Release.MayDeploy("shop", "6", contracts, running), "the reasons against shop 6, with the price-api that runs there", "MayDeploy");
        Check.Sequence(["app 3 and price-api 2: not verified", "shop 5 and price-api 2: not verified"], Release.MayDeploy("price-api", "2", contracts, running), "the reasons against price-api 2, in the role of the provider", "MayDeploy: a missing result is not a good one");
        running["shop"] = "6"; running.Remove("app");
        Check.Sequence([], Release.MayDeploy("price-api", "2", contracts, running), "the reasons when shop 6 runs, and the app is not installed here", "MayDeploy");
        running.Remove("price-api");
        Check.Sequence(["shop 6 needs price-api, which does not run there"], Release.MayDeploy("shop", "6", contracts, running), "the reasons when the provider does not run there", "MayDeploy");
    }
}
