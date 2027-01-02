using System.Text.Json;

public sealed record LogEntry(string TraceId, string Level, string Message, string RawLine);

/// <summary>Extracts W3C traceparent trace IDs and correlates them to server JSONL log lines.</summary>
public static class TraceCorrelator
{
    public static string? ExtractTraceId(string? traceParent)
    {
        // lab:begin Step 4: validate W3C traceparent (00-<32hex>-<16hex>-<2hex>) and reject all-zero trace IDs.
        // lab:give return null;
        if (string.IsNullOrWhiteSpace(traceParent)) return null;
        var parts = traceParent.Trim().Split('-');
        if (parts.Length != 4) return null;
        if (parts[0].Length != 2 || parts[2].Length != 16 || parts[3].Length != 2) return null;
        var traceId = parts[1];
        if (traceId.Length != 32 || !IsLowerOrUpperHex(traceId)) return null;
        if (traceId.All(c => c == '0')) return null;
        return traceId.ToLowerInvariant();
        // lab:end
    }

    public static LogEntry[] MatchLogs(string? traceParent, string jsonlLogs)
    {
        // lab:begin Step 4: parse each JSONL line and return entries whose traceId matches the extracted trace ID.
        // lab:give return [];
        var traceId = ExtractTraceId(traceParent);
        if (traceId is null) return [];

        var matches = new List<LogEntry>();
        foreach (var line in jsonlLogs.ReplaceLineEndings("\n").Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0) continue;
            using var doc = JsonDocument.Parse(trimmed);
            var root = doc.RootElement;
            if (!root.TryGetProperty("traceId", out var tidProp)) continue;
            var tid = tidProp.GetString();
            if (!string.Equals(tid, traceId, StringComparison.OrdinalIgnoreCase)) continue;
            var level = root.TryGetProperty("level", out var lvl) ? lvl.GetString() ?? "INFO" : "INFO";
            var msg = root.TryGetProperty("msg", out var m) ? m.GetString() ?? "" : "";
            matches.Add(new(traceId, level, msg, trimmed));
        }

        return matches.ToArray();
        // lab:end
    }

    private static bool IsLowerOrUpperHex(string value)
    {
        foreach (var ch in value)
        {
            var isHex = (ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F');
            if (!isHex) return false;
        }
        return true;
    }
}
