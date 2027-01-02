using System.Text.RegularExpressions;

public sealed record FailureCluster(
    string Signature,
    int Count,
    string[] TestNames);

/// <summary>Normalizes noisy failure strings and collapses identical outages into clusters.</summary>
public static class FailureClusterer
{
    private static readonly Regex IsoTimestampPattern = new(@"\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d+)?(?:Z|[+-]\d{2}:\d{2})", RegexOptions.Compiled);
    private static readonly Regex GuidPattern = new(@"\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b", RegexOptions.Compiled);
    private static readonly Regex RequestIdPattern = new(@"(?i)(requestId=|reqId=|x-request-id:\s*|req-)([A-Za-z0-9-]+)", RegexOptions.Compiled);
    private static readonly Regex PortWordPattern = new(@"(?i)(\bport\s+)\d{2,5}\b", RegexOptions.Compiled);
    private static readonly Regex ColonPortPattern = new(@"(?<=\w|\d):\d{2,5}\b", RegexOptions.Compiled);
    private static readonly Regex WhitespacePattern = new(@"\s+", RegexOptions.Compiled);

    public static string Normalize(string message)
    {
        // lab:begin Step 3: strip ISO timestamps, GUIDs, request IDs, and port numbers, then collapse whitespace.
        // lab:give return message;
        var text = message;
        text = IsoTimestampPattern.Replace(text, "<ts>");
        text = GuidPattern.Replace(text, "<guid>");
        text = RequestIdPattern.Replace(text, "$1<req>");
        text = PortWordPattern.Replace(text, "$1<port>");
        text = ColonPortPattern.Replace(text, ":<port>");
        text = WhitespacePattern.Replace(text, " ").Trim();
        return text;
        // lab:end
    }

    public static FailureCluster[] Cluster(IEnumerable<TestRecord> results)
    {
        // lab:begin Step 3: group Failed tests by normalized signature, ordered by Count desc then Signature asc.
        // lab:give return [];
        return results
            .Where(r => r.Outcome.Equals("Failed", StringComparison.OrdinalIgnoreCase))
            .GroupBy(r => Normalize(r.ErrorMessage ?? "unknown error"), StringComparer.Ordinal)
            .Select(g => new FailureCluster(g.Key, g.Count(), g.Select(r => r.Name).Order(StringComparer.Ordinal).ToArray()))
            .OrderByDescending(c => c.Count)
            .ThenBy(c => c.Signature, StringComparer.Ordinal)
            .ToArray();
        // lab:end
    }
}
