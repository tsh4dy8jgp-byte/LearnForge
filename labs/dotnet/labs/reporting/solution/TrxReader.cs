using System.Xml;

public sealed record TestRecord(
    string TestId,
    string Name,
    string Outcome,
    string? ErrorMessage,
    string? TraceParent,
    double DurationMs);

public sealed record TrxReport(
    int Passed,
    int Failed,
    int Skipped,
    TestRecord[] Results);

/// <summary>Streams a .trx XML document with XmlReader without loading a full DOM.</summary>
public static class TrxReader
{
    public static TrxReport Parse(string xml)
    {
        // lab:begin Step 1: stream <UnitTestResult> entries with XmlReader and count Passed, Failed, and NotExecuted/Skipped.
        // lab:give return new(0, 0, 0, []);
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            IgnoreWhitespace = true,
            IgnoreComments = true
        };
        using var reader = XmlReader.Create(new StringReader(xml), settings);

        int passed = 0, failed = 0, skipped = 0;
        var results = new List<TestRecord>();

        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element || reader.LocalName != "UnitTestResult")
                continue;

            var testId = reader.GetAttribute("testId") ?? "";
            var name = reader.GetAttribute("testName") ?? "";
            var outcome = reader.GetAttribute("outcome") ?? "";
            var durationMs = ParseDurationMs(reader.GetAttribute("duration"));
            string? message = null;
            string? traceParent = null;

            if (!reader.IsEmptyElement)
            {
                using var sub = reader.ReadSubtree();
                while (sub.Read())
                {
                    if (sub.NodeType != XmlNodeType.Element)
                        continue;

                    if (sub.LocalName == "Message")
                    {
                        message = sub.ReadElementContentAsString().Trim();
                    }
                    else if (sub.LocalName == "StdOut")
                    {
                        var stdOut = sub.ReadElementContentAsString();
                        foreach (var line in stdOut.ReplaceLineEndings("\n").Split('\n'))
                        {
                            var trimmed = line.Trim();
                            if (trimmed.StartsWith("traceparent:", StringComparison.OrdinalIgnoreCase))
                                traceParent = trimmed["traceparent:".Length..].Trim();
                        }
                    }
                }
            }

            switch (outcome.ToLowerInvariant())
            {
                case "passed": passed++; break;
                case "failed": failed++; break;
                case "notexecuted" or "skipped" or "inconclusive": skipped++; break;
            }

            results.Add(new(testId, name, outcome, message, traceParent, durationMs));
        }

        return new(passed, failed, skipped, results.ToArray());
        // lab:end
    }

    private static double ParseDurationMs(string? raw) =>
        TimeSpan.TryParse(raw, out var ts) ? ts.TotalMilliseconds : 0;
}
