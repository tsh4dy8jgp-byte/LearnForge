using System.Net;
using System.Text;
using Labs.Checks;

public sealed class StubInnerHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => Task.FromResult(responder(request));
}

public static class SampleHar
{
    public const string Json = """
    {
      "log": {
        "entries": [
          {
            "startedDateTime": "2026-06-01T10:00:00.000Z",
            "time": 120.5,
            "request": {
              "method": "GET",
              "url": "https://shop.local/api/orders?page=1&sort=asc",
              "queryString": [
                { "name": "page", "value": "1" },
                { "name": "sort", "value": "asc" }
              ],
              "headers": [
                { "name": "Accept", "value": "application/json" },
                { "name": "Authorization", "value": "[REDACTED]" }
              ]
            },
            "response": {
              "status": 200,
              "headers": [
                { "name": "Content-Type", "value": "application/json" }
              ],
              "content": { "text": "{\"orders\":[]}" }
            },
            "timings": { "blocked": -1, "connect": 12.5, "wait": 95.0, "receive": 13.0 }
          },
          {
            "startedDateTime": "2026-06-01T10:00:00.500Z",
            "time": 450.0,
            "request": {
              "method": "POST",
              "url": "https://shop.local/api/checkout",
              "headers": [
                { "name": "Content-Type", "value": "application/json" }
              ],
              "postData": { "text": "{\"item\":\"tea\"}" }
            },
            "response": {
              "status": 201,
              "headers": [],
              "content": { "text": "{\"id\":\"o1\"}" }
            },
            "timings": { "blocked": 15.0, "connect": 20.0, "wait": 380.0, "receive": 35.0 }
          }
        ]
      }
    }
    """;
}

public static class Step1
{
    public static void Run()
    {
        var entries = HarParser.Parse(SampleHar.Json);
        Check.Equal(2, entries.Count, "parsed entry count", "HarParser.Parse");
        var first = entries[0];
        Check.Equal("GET", first.Method, "first method", "HarParser.Parse");
        Check.Equal("/api/orders", first.Path, "first absolute path without query", "HarParser.Parse: uri.AbsolutePath");
        Check.Equal(200, first.Status, "first status", "HarParser.Parse");
        Check.Equal(120.5, first.TimeMs, "first duration ms", "HarParser.Parse");
        Check.Equal("application/json", first.RequestHeaders["accept"], "case-insensitive request header", "HarParser.Parse");
        Check.Equal(0.0, first.Timings.Blocked, "negative blocked timing clamped to 0", "HarParser.Parse: ReadTiming");
        Check.Equal(95.0, first.Timings.Wait, "wait timing", "HarParser.Parse");
        Check.Equal("1", first.Query["page"], "query string parsed", "HarParser.Parse");
    }
}

public static class Step2
{
    public static void Run()
    {
        var baseTime = new DateTimeOffset(2026, 6, 1, 10, 0, 0, TimeSpan.Zero);
        HarEntry Make(string method, string path, double offsetMs) => new(
            baseTime.AddMilliseconds(offsetMs), method, $"https://shop.local{path}", path,
            new Dictionary<string, string>(), 200, 10,
            new Dictionary<string, string>(), new Dictionary<string, string>(),
            new HarTimings(0, 0, 10, 0));

        var entries = new[]
        {
            Make("GET", "/api/item", 0),
            Make("GET", "/api/item", 200),
            Make("GET", "/api/item", 400),
            Make("POST", "/api/item", 450),
            // Separated well beyond windowMs=2000: should NOT merge with first burst
            Make("GET", "/api/item", 5000),
            Make("GET", "/api/item", 5200),
        };
        var bursts = TrafficAnalyzer.FindNPlusOne(entries, minCount: 3, windowMs: 2000);
        Check.Equal(1, bursts.Count, "exactly one burst within 2000ms window", "TrafficAnalyzer.FindNPlusOne: windowMs + Method");
        Check.Equal("GET", bursts[0].Method, "burst method", "TrafficAnalyzer.FindNPlusOne");
        Check.Equal("/api/item", bursts[0].Path, "burst path", "TrafficAnalyzer.FindNPlusOne");
        Check.Equal(3, bursts[0].Count, "burst count excludes POST and later window", "TrafficAnalyzer.FindNPlusOne");
        Check.Equal(400.0, bursts[0].SpanMs, "burst span ms", "TrafficAnalyzer.FindNPlusOne");
    }
}

public static class Step3
{
    public static void Run()
    {
        var entries = HarParser.Parse(SampleHar.Json);
        var bottleneck = TrafficAnalyzer.FindBottleneck(entries);
        Check.Equal("POST", bottleneck.Method, "slowest method", "TrafficAnalyzer.FindBottleneck");
        Check.Equal("/api/checkout", bottleneck.Path, "slowest path", "TrafficAnalyzer.FindBottleneck");
        Check.Equal(450.0, bottleneck.TimeMs, "slowest total time ms", "TrafficAnalyzer.FindBottleneck");
        Check.Equal("wait", bottleneck.DominantPhase, "dominant timing phase", "TrafficAnalyzer.FindBottleneck");
        Check.Equal(380.0, bottleneck.DominantPhaseMs, "dominant timing phase ms", "TrafficAnalyzer.FindBottleneck");
        Check.Throws<InvalidOperationException>(() => TrafficAnalyzer.FindBottleneck([]), "empty list throws", "TrafficAnalyzer.FindBottleneck");
    }
}

public static class Step4
{
    public static async Task Run()
    {
        var inner = new StubInnerHandler(_ =>
        {
            var resp = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"user":{"email":"alice@example.com","token":"tok-99"},"note":"Bearer super-secret"}""", Encoding.UTF8, "application/json"),
            };
            resp.Headers.TryAddWithoutValidation("Set-Cookie", "sid=abc123; HttpOnly");
            return resp;
        });

        using var handler = new RedactingHandler(inner);
        using var client = new HttpClient(handler);

        var req = new HttpRequestMessage(HttpMethod.Post, "https://shop.local/login")
        {
            Content = new StringContent("""{"email":"alice@example.com","password":"pw!","items":[{"secret":"s1"}]}""", Encoding.UTF8, "application/json"),
        };
        req.Headers.TryAddWithoutValidation("Authorization", "Bearer my-jwt-token");
        req.Headers.TryAddWithoutValidation("Cookie", "session=xyz");
        req.Headers.TryAddWithoutValidation("X-Trace-Id", "trace-42");

        await client.SendAsync(req);
        Check.Equal(1, handler.Captured.Count, "one exchange captured", "RedactingHandler.SendAsync");
        var ex = handler.Captured[0];
        Check.Equal("[REDACTED]", ex.RequestHeaders["Authorization"], "Authorization header redacted", "RedactingHandler");
        Check.Equal("[REDACTED]", ex.RequestHeaders["Cookie"], "Cookie header redacted", "RedactingHandler");
        Check.Equal("[REDACTED]", ex.ResponseHeaders["Set-Cookie"], "Set-Cookie header redacted", "RedactingHandler");
        Check.Equal("trace-42", ex.RequestHeaders["X-Trace-Id"], "non-secret header preserved", "RedactingHandler");
        Check.That(ex.RequestBody is not null && !ex.RequestBody.Contains("pw!") && !ex.RequestBody.Contains("alice@example.com") && !ex.RequestBody.Contains("s1"), "nested request secrets redacted", ex.RequestBody ?? "null", "JsonSanitizer.Scrub");
        Check.That(ex.ResponseBody is not null && !ex.ResponseBody.Contains("tok-99") && !ex.ResponseBody.Contains("super-secret") && !ex.ResponseBody.Contains("alice@example.com"), "response JSON and Bearer secrets redacted", ex.ResponseBody ?? "null", "JsonSanitizer.Scrub");
    }
}

public static class Step5
{
    public static void Run()
    {
        var entries = HarParser.Parse(SampleHar.Json);
        var budgets = new[]
        {
            new EndpointBudget("GET", "/api/orders", 200, 150),
            new EndpointBudget("POST", "/api/checkout", 200, 300),
            new EndpointBudget("GET", "/api/profile", 200, 100),
        };
        var violations = BudgetChecker.Evaluate(entries, budgets);
        Check.Equal(3, violations.Count, "flags status, latency, and missing endpoint", Check.Show(violations));
        Check.That(violations.Any(v => v.Kind == "LatencyRegression" && v.Path == "/api/checkout"), "latency regression on /api/checkout", Check.Show(violations), "BudgetChecker.Evaluate");
        Check.That(violations.Any(v => v.Kind == "StatusRegression" && v.Path == "/api/checkout"), "status regression on /api/checkout", Check.Show(violations), "BudgetChecker.Evaluate");
        Check.That(violations.Any(v => v.Kind == "MissingEndpoint" && v.Path == "/api/profile"), "missing endpoint /api/profile", Check.Show(violations), "BudgetChecker.Evaluate");
    }
}

public static class Step6
{
    public static void Run()
    {
        var clean = HarParser.Parse(SampleHar.Json);
        var stubs = StubExporter.Convert(clean);
        Check.Equal(2, stubs.Count, "two strict stubs generated", "StubExporter.Convert");
        Check.Equal("GET", stubs[0].Method, "stub method", "StubExporter.Convert");
        Check.Equal("/api/orders", stubs[0].Path, "stub path", "StubExporter.Convert");
        Check.Equal("1", stubs[0].RequiredQuery["page"], "non-secret query kept", "StubExporter.Convert");
        Check.Equal("application/json", stubs[0].RequiredHeaders["Accept"], "non-secret header kept", "StubExporter.Convert");
        Check.That(!stubs[0].RequiredHeaders.ContainsKey("Authorization"), "redacted auth header omitted from matchers", "Authorization still present", "StubExporter.Convert");

        var wildcard = new HarEntry(
            DateTimeOffset.UnixEpoch, "GET", "https://shop.local/api/*", "/api/*",
            new Dictionary<string, string>(), 200, 10,
            new Dictionary<string, string>(), new Dictionary<string, string>(),
            new HarTimings(0, 0, 10, 0));
        Check.Throws<InvalidOperationException>(() => StubExporter.Convert([wildcard]), "wildcard path rejected", "StubExporter.Convert: reject '*'");

        var leakedHeader = new HarEntry(
            DateTimeOffset.UnixEpoch, "GET", "https://shop.local/api/me", "/api/me",
            new Dictionary<string, string>(), 200, 10,
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Authorization"] = "Bearer real-token" },
            new Dictionary<string, string>(),
            new HarTimings(0, 0, 10, 0));
        Check.Throws<InvalidOperationException>(() => StubExporter.Convert([leakedHeader]), "unredacted Authorization header rejected", "StubExporter.Convert: secret headers");

        var leakedBody = new HarEntry(
            DateTimeOffset.UnixEpoch, "POST", "https://shop.local/api/login", "/api/login",
            new Dictionary<string, string>(), 200, 10,
            new Dictionary<string, string>(), new Dictionary<string, string>(),
            new HarTimings(0, 0, 10, 0),
            RequestBody: """{"password":"raw-password"}""");
        Check.Throws<InvalidOperationException>(() => StubExporter.Convert([leakedBody]), "unredacted password in body rejected", "StubExporter.Convert: ContainsSecret");
    }
}
