using System.Net;
using System.Net.Http.Json;
using System.Text;
using Labs.Checks;
using WireMock.Server;

public static class Stubbed
{
    public static async Task With(Action<WireMockServer> set, Func<WireMockServer, HttpClient, Task> action)
    {
        using var server = WireMockServer.Start(new WireMock.Settings.WireMockServerSettings { Urls = ["http://127.0.0.1:0"] });
        set(server);
        using var http = new HttpClient { BaseAddress = new(server.Url!), Timeout = TimeSpan.FromSeconds(8) };
        await action(server, http);
    }
    public static StringContent Json(string text) => new(text, Encoding.UTF8, "application/json");
}

public static class Step1
{
    public static Task Run() => Stubbed.With(Stubs.Tea, async (_, http) =>
    {
        var answer = await http.GetAsync("/products/tea");
        Check.Equal(HttpStatusCode.OK, answer.StatusCode, "the status of GET /products/tea", "Tea");
        Check.Equal("""{"name":"tea","cents":450}""", (await answer.Content.ReadAsStringAsync()).Replace(" ", "").ReplaceLineEndings(""), "the body", "Tea");
        Check.Equal("application/json", answer.Content.Headers.ContentType?.MediaType, "the type", "Tea");
        Check.Equal(HttpStatusCode.NotFound, (await http.PostAsync("/products/tea", null)).StatusCode, "the status of a POST to this address", "Tea: UsingGet");
    });
}

public static class Step2
{
    public static Task Run() => Stubbed.With(Stubs.Payments, async (_, http) =>
    {
        async Task<int> Pay(string body, string? token)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/payments") { Content = Stubbed.Json(body) };
            if (token is not null) request.Headers.Add("Authorization", token);
            return (int)(await http.SendAsync(request)).StatusCode;
        }
        Check.Equal(201, await Pay("""{"currency":"EUR","cents":450}""", "Bearer test"), "the status of a good payment", "Payments");
        Check.Equal(404, await Pay("""{"currency":"EUR","cents":450}""", "Bearer old"), "the status without the right token", "Payments: WithHeader");
        Check.Equal(404, await Pay("""{"currency":"USD","cents":450}""", "Bearer test"), "the status for another currency", "Payments: WithBody");
    });
}

public static class Step3
{
    public static Task Run() => Stubbed.With(Stubs.Recovers, async (_, http) =>
    {
        var seen = new List<string>();
        for (var i = 0; i < 3; i++) { var answer = await http.GetAsync("/stock"); seen.Add($"{(int)answer.StatusCode} {(answer.IsSuccessStatusCode ? await answer.Content.ReadAsStringAsync() : "")}".Trim()); }
        Check.Sequence(["503", "200 12", "200 12"], seen, "the answers to three requests", "Recovers: states of a scenario");
    });
}

public static class Step4
{
    public static async Task Run()
    {
        await Stubbed.With(Stubs.Slow, async (_, http) =>
        {
            using var limit = new CancellationTokenSource(1000);
            try { await http.GetAsync("/slow", limit.Token); Check.Fail("an answer that takes longer than 1 second", "it came at once", "Slow"); } catch (OperationCanceledException) { }
        });
        await Stubbed.With(Stubs.Garbage, async (_, http) =>
        {
            var answer = await http.GetAsync("/broken");
            Check.Equal(HttpStatusCode.OK, answer.StatusCode, "the status of GET /broken", "Garbage");
            var body = await answer.Content.ReadAsStringAsync();
            try { System.Text.Json.JsonDocument.Parse(body).Dispose(); } catch (System.Text.Json.JsonException) when (body.Length > 0) { return; } catch (System.Text.Json.JsonException) { }
            Check.Fail("bytes that nobody can read", body.Length == 0 ? "an empty body" : body, "Garbage: WithFault");
        });
    }
}

public static class Step5
{
    public static Task Run() => Stubbed.With(_ => { }, async (server, http) =>
    {
        foreach (var (path, key) in new[] { ("/orders", "k1"), ("/mails", "x"), ("/orders", "k1"), ("/orders", null), ("/orders", "k2") })
        {
            var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = Stubbed.Json("{}") };
            if (key is not null) request.Headers.Add("Idempotency-Key", key);
            await http.SendAsync(request);
        }
        Check.Sequence(["k1", "k1", "k2"], Stubs.Keys(server), "the keys of the requests to /orders", "Keys: only /orders, and a request can lack the header");
    });
}

public static class Step6
{
    public static Task Run() => Stubbed.With(Stubs.Tea, async (server, http) =>
    {
        await http.GetAsync("/products/tea"); await http.GetAsync("/product/tea"); await http.DeleteAsync("/products/tea");
        Check.Sequence(["GET /product/tea", "DELETE /products/tea"], Stubs.Unmatched(server), "the requests without a stub", "Unmatched");
    });
}

public static class Step7
{
    public static async Task Run()
    {
        using var shop = new StubbedShop();
        using var http = new HttpClient { BaseAddress = shop.Address };
        shop.Stub("GET", "/products/tea", 200, "4.50");
        Check.Equal("4.50", await http.GetStringAsync("/products/tea"), "the answer of a stub", "StubbedShop.Stub");
        shop.EndTest(failed: false);
        Check.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/products/tea")).StatusCode, "the same address in the next test", "EndTest: stubs of the last test are gone");
        var missing = Check.Throws<InvalidOperationException>(() => shop.EndTest(failed: false), "the end of a test with a request that has no stub", "EndTest");
        Check.That(missing.Message.Contains("no stub: GET /products/tea"), "a message with \"no stub: GET /products/tea\"", missing.Message, "EndTest");
        shop.Stub("GET", "/a", 200, ""); shop.Stub("POST", "/mails", 202, "");
        await http.GetAsync("/a");
        InvalidOperationException unused;
        unused = Check.Throws<InvalidOperationException>(() => shop.EndTest(failed: false), "the end of a test with a stub that was never called", "EndTest");
        Check.That(unused.Message.Contains("never called: POST /mails") && !unused.Message.Contains("/a"), "a message with \"never called: POST /mails\" only", unused.Message, "EndTest");
        try { shop.EndTest(failed: false); } catch (InvalidOperationException error) { Check.Fail("a clean start for the next test, also after an exception", error.Message, "EndTest: reset before you throw"); }
        await http.GetAsync("/x");
        try { shop.EndTest(failed: true); } catch (InvalidOperationException) { Check.Fail("no exception when the test has failed already", "it would hide the first failure", "EndTest: failed"); }
        shop.EndTest(failed: false);
    }
}

public static class Step8
{
    public static async Task Run()
    {
        using var server = WireMock.Server.WireMockServer.Start();
        Memory.StubTransientThenCreated(server);
        using var http = new HttpClient { BaseAddress = new Uri(server.Url!) };
        var first = await http.PostAsync("/orders", new StringContent("tea"));
        var second = await http.PostAsync("/orders", new StringContent("tea"));
        var third = await http.PostAsync("/orders", new StringContent("tea"));
        Check.Equal(System.Net.HttpStatusCode.ServiceUnavailable, first.StatusCode, "first POST /orders status", "Memory.StubTransientThenCreated");
        Check.Equal(System.Net.HttpStatusCode.Created, second.StatusCode, "second POST /orders status", "Memory.StubTransientThenCreated");
        Check.Equal("created", await second.Content.ReadAsStringAsync(), "second POST /orders body", "Memory.StubTransientThenCreated");
        Check.Equal(System.Net.HttpStatusCode.Created, third.StatusCode, "third POST /orders status stays 201", "Memory.StubTransientThenCreated: keep the ready state");
    }
}
