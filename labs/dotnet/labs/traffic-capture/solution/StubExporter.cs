public sealed record StubDescriptor(
    string Method,
    string Path,
    IReadOnlyDictionary<string, string> RequiredQuery,
    IReadOnlyDictionary<string, string> RequiredHeaders,
    int Status,
    string? ResponseBody);

public static class StubExporter
{
    private static readonly HashSet<string> VolatileHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Host",
        "Content-Length",
        "User-Agent",
        "Date",
        "Connection",
        "Accept-Encoding",
    };

    public static IReadOnlyList<StubDescriptor> Convert(IReadOnlyList<HarEntry> entries)
    {
        // lab:begin Step 6 (challenge): convert scrubbed HAR entries into strict WireMock-style StubDescriptors, rejecting wildcards and unredacted secrets.
        var stubs = new List<StubDescriptor>();
        foreach (var entry in entries)
        {
            var method = (entry.Method ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(method) || method == "*" || method == "ANY")
                throw new InvalidOperationException($"Wildcard method '{entry.Method}' is not allowed in strict stubs.");

            var path = entry.Path ?? "";
            if (string.IsNullOrWhiteSpace(path) || !path.StartsWith('/') || path.Contains('*'))
                throw new InvalidOperationException($"Wildcard or invalid path '{entry.Path}' is not allowed in strict stubs.");

            var requiredHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (k, v) in entry.RequestHeaders)
            {
                if (JsonSanitizer.SensitiveHeaders.Contains(k))
                {
                    if (!string.Equals(v, JsonSanitizer.Redacted, StringComparison.Ordinal))
                        throw new InvalidOperationException($"Unredacted secret header '{k}' on {method} {path}.");
                    continue;
                }
                if (JsonSanitizer.ContainsSecret(v))
                    throw new InvalidOperationException($"Unredacted secret value in header '{k}' on {method} {path}.");
                if (!VolatileHeaders.Contains(k))
                    requiredHeaders[k] = v;
            }

            foreach (var (k, v) in entry.ResponseHeaders)
            {
                if (JsonSanitizer.SensitiveHeaders.Contains(k) && !string.Equals(v, JsonSanitizer.Redacted, StringComparison.Ordinal))
                    throw new InvalidOperationException($"Unredacted secret response header '{k}' on {method} {path}.");
            }

            var requiredQuery = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (k, v) in entry.Query)
            {
                if (JsonSanitizer.SensitiveFields.Contains(k))
                {
                    if (!string.Equals(v, JsonSanitizer.Redacted, StringComparison.Ordinal))
                        throw new InvalidOperationException($"Unredacted secret query parameter '{k}' on {method} {path}.");
                    continue;
                }
                if (JsonSanitizer.ContainsSecret(v))
                    throw new InvalidOperationException($"Unredacted secret value in query parameter '{k}' on {method} {path}.");
                requiredQuery[k] = v;
            }

            if (JsonSanitizer.ContainsSecret(entry.RequestBody))
                throw new InvalidOperationException($"Unredacted secret in request body on {method} {path}.");
            if (JsonSanitizer.ContainsSecret(entry.ResponseBody))
                throw new InvalidOperationException($"Unredacted secret in response body on {method} {path}.");

            stubs.Add(new StubDescriptor(method, path, requiredQuery, requiredHeaders, entry.Status, entry.ResponseBody));
        }
        return stubs;
        // lab:end
    }
}
