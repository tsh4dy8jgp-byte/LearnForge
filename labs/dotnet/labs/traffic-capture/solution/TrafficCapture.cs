using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

public sealed record HarTimings(double Blocked, double Connect, double Wait, double Receive);

public sealed record HarEntry(
    DateTimeOffset StartedAt,
    string Method,
    string Url,
    string Path,
    IReadOnlyDictionary<string, string> Query,
    int Status,
    double TimeMs,
    IReadOnlyDictionary<string, string> RequestHeaders,
    IReadOnlyDictionary<string, string> ResponseHeaders,
    HarTimings Timings,
    string? RequestBody = null,
    string? ResponseBody = null);

public sealed record DuplicateBurst(string Method, string Path, int Count, double SpanMs);

public sealed record SlowestRequest(string Method, string Path, double TimeMs, string DominantPhase, double DominantPhaseMs);

public sealed record CapturedExchange(
    string Method,
    string Path,
    int Status,
    IReadOnlyDictionary<string, string> RequestHeaders,
    IReadOnlyDictionary<string, string> ResponseHeaders,
    string? RequestBody,
    string? ResponseBody);

public sealed record EndpointBudget(string Method, string Path, int ExpectedStatus, double MaxTimeMs);

public sealed record BudgetViolation(string Kind, string Method, string Path, string Detail);

public static class HarParser
{
    public static IReadOnlyList<HarEntry> Parse(string harJson)
    {
        // lab:begin Step 1: parse HAR JSON log.entries into HarEntry records with normalized paths and non-negative timings.
        using var doc = JsonDocument.Parse(harJson);
        var entriesEl = doc.RootElement.GetProperty("log").GetProperty("entries");
        var list = new List<HarEntry>();
        foreach (var e in entriesEl.EnumerateArray())
        {
            var startedAt = e.TryGetProperty("startedDateTime", out var dtEl)
                ? DateTimeOffset.Parse(dtEl.GetString()!, System.Globalization.CultureInfo.InvariantCulture)
                : DateTimeOffset.UnixEpoch;
            var timeMs = e.TryGetProperty("time", out var tEl) ? Math.Max(0, tEl.GetDouble()) : 0;

            var req = e.GetProperty("request");
            var method = req.GetProperty("method").GetString()!.ToUpperInvariant();
            var url = req.GetProperty("url").GetString()!;
            var uri = new Uri(url);
            var path = uri.AbsolutePath;

            var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (req.TryGetProperty("queryString", out var qsEl))
            {
                foreach (var q in qsEl.EnumerateArray())
                    query[q.GetProperty("name").GetString()!] = q.GetProperty("value").GetString() ?? "";
            }
            if (query.Count == 0 && !string.IsNullOrEmpty(uri.Query))
            {
                foreach (var part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    var idx = part.IndexOf('=');
                    if (idx >= 0)
                        query[Uri.UnescapeDataString(part[..idx])] = Uri.UnescapeDataString(part[(idx + 1)..]);
                    else
                        query[Uri.UnescapeDataString(part)] = "";
                }
            }

            var reqHeaders = ReadHeaders(req);
            string? reqBody = req.TryGetProperty("postData", out var pd) && pd.TryGetProperty("text", out var pdt)
                ? pdt.GetString()
                : null;

            var res = e.GetProperty("response");
            var status = res.GetProperty("status").GetInt32();
            var resHeaders = ReadHeaders(res);
            string? resBody = res.TryGetProperty("content", out var ct) && ct.TryGetProperty("text", out var ctt)
                ? ctt.GetString()
                : null;

            var timings = new HarTimings(0, 0, 0, 0);
            if (e.TryGetProperty("timings", out var tm))
            {
                timings = new HarTimings(
                    ReadTiming(tm, "blocked"),
                    ReadTiming(tm, "connect"),
                    ReadTiming(tm, "wait"),
                    ReadTiming(tm, "receive"));
            }

            list.Add(new HarEntry(startedAt, method, url, path, query, status, timeMs, reqHeaders, resHeaders, timings, reqBody, resBody));
        }
        return list;

        static Dictionary<string, string> ReadHeaders(JsonElement parent)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!parent.TryGetProperty("headers", out var hs)) return dict;
            foreach (var h in hs.EnumerateArray())
                dict[h.GetProperty("name").GetString()!] = h.GetProperty("value").GetString() ?? "";
            return dict;
        }

        static double ReadTiming(JsonElement tm, string name) =>
            tm.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? Math.Max(0, v.GetDouble()) : 0;
        // lab:end
    }
}

public static class TrafficAnalyzer
{
    public static IReadOnlyList<DuplicateBurst> FindNPlusOne(IReadOnlyList<HarEntry> entries, int minCount = 3, double windowMs = 2000)
    {
        // lab:begin Step 2: detect bursts of duplicate (Method, Path) calls within windowMs.
        var bursts = new List<DuplicateBurst>();
        var groups = entries.GroupBy(e => (Method: e.Method.ToUpperInvariant(), e.Path));
        foreach (var group in groups)
        {
            var ordered = group.OrderBy(e => e.StartedAt).ToList();
            var cluster = new List<HarEntry>();
            foreach (var entry in ordered)
            {
                if (cluster.Count > 0 && (entry.StartedAt - cluster[0].StartedAt).TotalMilliseconds > windowMs)
                {
                    if (cluster.Count >= minCount)
                        bursts.Add(new DuplicateBurst(group.Key.Method, group.Key.Path, cluster.Count, (cluster[^1].StartedAt - cluster[0].StartedAt).TotalMilliseconds));
                    cluster.Clear();
                }
                cluster.Add(entry);
            }
            if (cluster.Count >= minCount)
                bursts.Add(new DuplicateBurst(group.Key.Method, group.Key.Path, cluster.Count, (cluster[^1].StartedAt - cluster[0].StartedAt).TotalMilliseconds));
        }
        return bursts
            .OrderBy(b => b.Method, StringComparer.Ordinal)
            .ThenBy(b => b.Path, StringComparer.Ordinal)
            .ThenByDescending(b => b.Count)
            .ToArray();
        // lab:end
    }

    public static SlowestRequest FindBottleneck(IReadOnlyList<HarEntry> entries)
    {
        // lab:begin Step 3: find the slowest request and its dominant timing phase (blocked, connect, wait, receive).
        if (entries.Count == 0)
            throw new InvalidOperationException("Cannot find a bottleneck in an empty capture.");
        var slowest = entries.MaxBy(e => e.TimeMs)!;
        var phases = new (string Name, double Ms)[]
        {
            ("blocked", slowest.Timings.Blocked),
            ("connect", slowest.Timings.Connect),
            ("wait", slowest.Timings.Wait),
            ("receive", slowest.Timings.Receive),
        };
        var dominant = phases[0];
        foreach (var p in phases)
        {
            if (p.Ms > dominant.Ms)
                dominant = p;
        }
        return new SlowestRequest(slowest.Method.ToUpperInvariant(), slowest.Path, slowest.TimeMs, dominant.Name, dominant.Ms);
        // lab:end
    }
}

public static class JsonSanitizer
{
    public const string Redacted = "[REDACTED]";

    public static readonly HashSet<string> SensitiveHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization",
        "Proxy-Authorization",
        "Cookie",
        "Set-Cookie",
        "X-Api-Key",
    };

    public static readonly HashSet<string> SensitiveFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "password",
        "passwd",
        "token",
        "access_token",
        "refresh_token",
        "secret",
        "api_key",
        "email",
    };

    public static string? Scrub(string? text)
    {
        // lab:begin Step 4: redact Bearer tokens, email addresses, and sensitive JSON fields recursively.
        if (string.IsNullOrEmpty(text)) return text;
        try
        {
            var node = JsonNode.Parse(text);
            if (node is not null)
            {
                ScrubNode(node);
                return node.ToJsonString();
            }
        }
        catch (JsonException)
        {
            // Fall through to plain-text scrubbing.
        }
        return ScrubPlainText(text);

        static void ScrubNode(JsonNode? node)
        {
            switch (node)
            {
                case JsonObject obj:
                    foreach (var key in obj.Select(kv => kv.Key).ToList())
                    {
                        if (SensitiveFields.Contains(key))
                            obj[key] = Redacted;
                        else if (obj[key] is JsonValue val && val.TryGetValue<string>(out var s))
                            obj[key] = ScrubPlainText(s);
                        else
                            ScrubNode(obj[key]);
                    }
                    break;
                case JsonArray arr:
                    for (var i = 0; i < arr.Count; i++)
                    {
                        if (arr[i] is JsonValue val && val.TryGetValue<string>(out var s))
                            arr[i] = ScrubPlainText(s);
                        else
                            ScrubNode(arr[i]);
                    }
                    break;
            }
        }

        static string ScrubPlainText(string s)
        {
            var result = BearerRegex.Replace(s, "Bearer [REDACTED]");
            result = EmailRegex.Replace(result, Redacted);
            return result;
        }
        // lab:end
    }

    public static bool ContainsSecret(string? text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        if (BearerRegex.IsMatch(text) && !text.Contains("Bearer [REDACTED]", StringComparison.Ordinal))
            return true;
        if (EmailRegex.IsMatch(text))
            return true;
        try
        {
            var node = JsonNode.Parse(text);
            return HasSensitiveJson(node);
        }
        catch (JsonException)
        {
            return false;
        }

        static bool HasSensitiveJson(JsonNode? node)
        {
            switch (node)
            {
                case JsonObject obj:
                    foreach (var (key, value) in obj)
                    {
                        if (SensitiveFields.Contains(key))
                        {
                            if (value is JsonValue v && v.TryGetValue<string>(out var str) && str == Redacted)
                                continue;
                            return true;
                        }
                        if (HasSensitiveJson(value)) return true;
                    }
                    return false;
                case JsonArray arr:
                    return arr.Any(HasSensitiveJson);
                default:
                    return false;
            }
        }
    }

    private static readonly Regex BearerRegex = new(@"Bearer\s+(?!\[REDACTED\])[^\s""',;]+", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex EmailRegex = new(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.Compiled);
}

public sealed class RedactingHandler(HttpMessageHandler inner) : DelegatingHandler(inner)
{
    private readonly List<CapturedExchange> _captured = [];
    public IReadOnlyList<CapturedExchange> Captured => _captured;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // lab:begin Step 4: send the request and record a redacted CapturedExchange transcript.
        var reqBody = request.Content is not null ? await request.Content.ReadAsStringAsync(cancellationToken) : null;
        var reqHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var h in request.Headers)
            reqHeaders[h.Key] = JsonSanitizer.SensitiveHeaders.Contains(h.Key)
                ? JsonSanitizer.Redacted
                : JsonSanitizer.Scrub(string.Join(", ", h.Value)) ?? "";
        if (request.Content is not null)
        {
            foreach (var h in request.Content.Headers)
                reqHeaders[h.Key] = JsonSanitizer.SensitiveHeaders.Contains(h.Key)
                    ? JsonSanitizer.Redacted
                    : string.Join(", ", h.Value);
        }

        var response = await base.SendAsync(request, cancellationToken);
        var resBody = response.Content is not null ? await response.Content.ReadAsStringAsync(cancellationToken) : null;
        var resHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var h in response.Headers)
            resHeaders[h.Key] = JsonSanitizer.SensitiveHeaders.Contains(h.Key)
                ? JsonSanitizer.Redacted
                : JsonSanitizer.Scrub(string.Join(", ", h.Value)) ?? "";
        if (response.Content is not null)
        {
            foreach (var h in response.Content.Headers)
                resHeaders[h.Key] = JsonSanitizer.SensitiveHeaders.Contains(h.Key)
                    ? JsonSanitizer.Redacted
                    : string.Join(", ", h.Value);
        }

        _captured.Add(new CapturedExchange(
            request.Method.Method.ToUpperInvariant(),
            request.RequestUri?.AbsolutePath ?? "/",
            (int)response.StatusCode,
            reqHeaders,
            resHeaders,
            JsonSanitizer.Scrub(reqBody),
            JsonSanitizer.Scrub(resBody)));

        return response;
        // lab:end
    }
}

public static class BudgetChecker
{
    public static IReadOnlyList<BudgetViolation> Evaluate(IReadOnlyList<HarEntry> entries, IReadOnlyList<EndpointBudget> budgets)
    {
        // lab:begin Step 5: compare captured entries against status and latency budgets, and flag missing endpoints.
        var violations = new List<BudgetViolation>();
        foreach (var budget in budgets)
        {
            var method = budget.Method.ToUpperInvariant();
            var matches = entries
                .Where(e => string.Equals(e.Method, method, StringComparison.OrdinalIgnoreCase) && string.Equals(e.Path, budget.Path, StringComparison.Ordinal))
                .ToList();
            if (matches.Count == 0)
            {
                violations.Add(new BudgetViolation("MissingEndpoint", method, budget.Path, "No captured request matched this budget."));
                continue;
            }
            foreach (var m in matches)
            {
                if (m.Status != budget.ExpectedStatus)
                    violations.Add(new BudgetViolation("StatusRegression", method, budget.Path, $"Expected {budget.ExpectedStatus} but got {m.Status}."));
                if (m.TimeMs > budget.MaxTimeMs)
                    violations.Add(new BudgetViolation("LatencyRegression", method, budget.Path, $"Took {m.TimeMs:0.#}ms (budget {budget.MaxTimeMs:0.#}ms)."));
            }
        }
        return violations
            .OrderBy(v => v.Kind, StringComparer.Ordinal)
            .ThenBy(v => v.Method, StringComparer.Ordinal)
            .ThenBy(v => v.Path, StringComparer.Ordinal)
            .ToArray();
        // lab:end
    }
}
