using Labs.Checks;
using Check = Labs.Checks.Check;

public static class Step1
{
    public static void Run()
    {
        var source = Check.Source("TrxReader.cs");
        Check.That(source.Contains("XmlReader"), "uses XmlReader", "XmlReader not found", "TrxReader.cs");
        Check.That(!source.Contains("XDocument") && !source.Contains("XmlDocument"),
            "streams without loading a full DOM (no XDocument/XmlDocument)",
            "found DOM loader XDocument or XmlDocument", "TrxReader.cs");

        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
              <Results>
                <UnitTestResult testId="id-1" testName="Cart.AddsItem" outcome="Passed" duration="00:00:00.1200000" />
                <UnitTestResult testId="id-2" testName="Checkout.Pay" outcome="Failed" duration="00:00:01.5000000">
                  <Output>
                    <StdOut>traceparent: 00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01</StdOut>
                    <ErrorInfo>
                      <Message>HTTP 503 from payment-api:5432</Message>
                    </ErrorInfo>
                  </Output>
                </UnitTestResult>
                <UnitTestResult testId="id-3" testName="Refund.Legacy" outcome="NotExecuted" duration="00:00:00.0000000" />
                <UnitTestResult testId="id-4" testName="Invoice.Pdf" outcome="Skipped" duration="00:00:00.0000000" />
                <UnitTestResult testId="id-5" testName="Search.Query" outcome="Passed" duration="00:00:00.0500000" />
              </Results>
            </TestRun>
            """;

        var report = TrxReader.Parse(xml);
        Check.Equal(2, report.Passed, "Passed count", "TrxReader.Parse");
        Check.Equal(1, report.Failed, "Failed count", "TrxReader.Parse");
        Check.Equal(2, report.Skipped, "skipped / NotExecuted count", "TrxReader.Parse");
        Check.Equal(5, report.Results.Length, "total TestRecord entries", "TrxReader.Parse");

        var failed = report.Results.Single(r => r.TestId == "id-2");
        Check.Equal("Checkout.Pay", failed.Name, "failed test name", "TrxReader.Parse");
        Check.Equal("HTTP 503 from payment-api:5432", failed.ErrorMessage, "failed error message", "TrxReader.Parse");
        Check.Equal("00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01", failed.TraceParent, "traceparent from StdOut", "TrxReader.Parse");
        Check.That(Math.Abs(failed.DurationMs - 1500.0) < 0.5, "duration in ms (1500)", $"{failed.DurationMs}", "TrxReader.Parse");

        // Verify streaming works cleanly on a larger generated document.
        var many = new System.Text.StringBuilder("<TestRun><Results>");
        for (var i = 0; i < 1500; i++)
            many.Append($"<UnitTestResult testId=\"t-{i}\" testName=\"Bulk.T{i}\" outcome=\"{(i % 10 == 0 ? "Failed" : "Passed")}\" duration=\"00:00:00.0100000\" />");
        many.Append("</Results></TestRun>");
        var big = TrxReader.Parse(many.ToString());
        Check.Equal(1350, big.Passed, "Passed count for 1500-test stream", "TrxReader.Parse");
        Check.Equal(150, big.Failed, "Failed count for 1500-test stream", "TrxReader.Parse");
    }
}

public static class Step2
{
    public static void Run()
    {
        var shard1 = new TrxReport(2, 0, 0, [
            new("a1", "Test.A1", "Passed", null, null, 10),
            new("shared-1", "Test.Shared", "Passed", null, null, 15)
        ]);
        var shard2 = new TrxReport(1, 1, 0, [
            new("b1", "Test.B1", "Failed", "boom", null, 20),
            new("shared-1", "Test.Shared", "Passed", null, null, 14)
        ]);
        var shard3 = new TrxReport(1, 0, 1, [
            new("c1", "Test.C1", "Passed", null, null, 12),
            new("c2", "Test.C2", "NotExecuted", null, null, 0)
        ]);
        var shard4 = new TrxReport(1, 0, 0, [
            new("d1", "Test.D1", "Passed", null, null, 8),
            new("b1", "Test.B1", "Failed", "boom", null, 21)
        ]);

        var merged = ShardMerger.Merge([shard1, shard2, shard3, shard4]);
        Check.Sequence(["b1", "shared-1"], merged.DuplicateTestIds, "duplicate TestIds across 4 shards", "ShardMerger.Merge");
        Check.Equal(4, merged.Passed, "unique Passed count", "ShardMerger.Merge");
        Check.Equal(1, merged.Failed, "unique Failed count", "ShardMerger.Merge");
        Check.Equal(1, merged.Skipped, "unique Skipped count", "ShardMerger.Merge");
        Check.Equal(6, merged.Results.Length, "unique result count", "ShardMerger.Merge");

        // Also check real sample shard files shipped with the lab.
        var dataDir = Path.Combine(Check.Work, "data");
        var realShards = Enumerable.Range(1, 4)
            .Select(i => TrxReader.Parse(File.ReadAllText(Path.Combine(dataDir, $"shard-{i}.trx"))))
            .ToArray();
        var realMerged = ShardMerger.Merge(realShards);
        Check.Sequence(["shared-dup-999"], realMerged.DuplicateTestIds, "duplicate across recorded shards", "ShardMerger.Merge");
        Check.Equal(9, realMerged.Results.Length, "distinct recorded tests", "ShardMerger.Merge");
    }
}

public static class Step3
{
    public static void Run()
    {
        var failures = Enumerable.Range(1, 10).Select(i => new TestRecord(
            $"out-{i}",
            $"Order.Test{i}",
            "Failed",
            $"2027-01-02T01:0{i % 10}:12.345Z Connect failed to db-host:{5400 + i} requestId=req-{1000 + i} trace {Guid.NewGuid()}",
            null,
            50)).Append(new TestRecord(
            "other-1",
            "Auth.Expired",
            "Failed",
            "2027-01-02T01:15:00Z Token rejected on port 8443 for req-abc123",
            null,
            10)).Append(new TestRecord(
            "ok-1",
            "Health.Ping",
            "Passed",
            null,
            null,
            5)).ToArray();

        var clusters = FailureClusterer.Cluster(failures);
        Check.Equal(2, clusters.Length, "number of clusters (10 outage copies collapse to 1, plus 1 distinct error)", "FailureClusterer.Cluster");
        Check.Equal(10, clusters[0].Count, "largest cluster count", "FailureClusterer.Cluster");
        Check.That(clusters[0].Signature.Contains("<guid>") && clusters[0].Signature.Contains("<ts>") && clusters[0].Signature.Contains("<port>") && clusters[0].Signature.Contains("<req>"),
            "normalized signature with <ts>, <guid>, <port>, <req>",
            clusters[0].Signature, "FailureClusterer.Normalize");
        Check.Equal(1, clusters[1].Count, "second cluster count", "FailureClusterer.Cluster");
        Check.That(clusters[1].Signature.Contains("port <port>"), "port number normalized in 'port 8443'", clusters[1].Signature, "FailureClusterer.Normalize");
    }
}

public static class Step4
{
    public static void Run()
    {
        var tp = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";
        Check.Equal("4bf92f3577b34da6a3ce929d0e0e4736", TraceCorrelator.ExtractTraceId(tp), "valid trace ID extraction", "TraceCorrelator.ExtractTraceId");
        Check.Equal(null, TraceCorrelator.ExtractTraceId("00-00000000000000000000000000000000-00f067aa0ba902b7-01"), "reject all-zero trace ID", "TraceCorrelator.ExtractTraceId");
        Check.Equal(null, TraceCorrelator.ExtractTraceId("invalid-header"), "reject malformed traceparent", "TraceCorrelator.ExtractTraceId");
        Check.Equal(null, TraceCorrelator.ExtractTraceId("00-ZZZZ2f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"), "reject non-hex trace ID", "TraceCorrelator.ExtractTraceId");

        var logs = """
            {"ts":"2027-01-02T01:00:01Z","traceId":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","level":"INFO","msg":"unrelated request"}
            {"ts":"2027-01-02T01:00:01Z","traceId":"4bf92f3577b34da6a3ce929d0e0e4736","level":"INFO","msg":"POST /orders started"}
            {"ts":"2027-01-02T01:00:02Z","traceId":"4BF92F3577B34DA6A3CE929D0E0E4736","level":"ERROR","msg":"DB pool exhausted"}
            """;

        var matched = TraceCorrelator.MatchLogs(tp, logs);
        Check.Equal(2, matched.Length, "matching log line count", "TraceCorrelator.MatchLogs");
        Check.Equal("POST /orders started", matched[0].Message, "first matching log message", "TraceCorrelator.MatchLogs");
        Check.Equal("ERROR", matched[1].Level, "second matching log level", "TraceCorrelator.MatchLogs");
        var recorded = TraceCorrelator.MatchLogs(tp, File.ReadAllText(Path.Combine(Check.Work, "data", "server.jsonl")));
        Check.Sequence(["POST /checkout started", "db-primary connection pool refused"],
            recorded.Select(line => line.Message).ToArray(), "only this checkout's events", "TraceCorrelator.MatchLogs");
        Check.Equal(0, TraceCorrelator.MatchLogs("00-00000000000000000000000000000000-00f067aa0ba902b7-01", logs).Length, "all-zero matches nothing", "TraceCorrelator.MatchLogs");
    }
}

public static class Step5
{
    public static void Run()
    {
        TestAttempt[] attempts =
        [
            new("t1", "Clean.Test", 1, "Passed"),
            new("t2", "Flaky.Checkout", 1, "Failed"),
            new("t2", "Flaky.Checkout", 2, "Passed"),
            new("t3", "Broken.Payment", 1, "Failed"),
            new("t3", "Broken.Payment", 2, "Failed"),
            new("t4", "Skipped.Legacy", 1, "NotExecuted")
        ];

        var summary = AttemptClassifier.Classify(attempts);
        Check.Sequence(["Clean.Test"], summary.PassedFirstAttempt, "passed on first attempt", "AttemptClassifier.Classify");
        Check.Sequence(["Flaky.Checkout"], summary.PassedAfterRetry, "passed after retry", "AttemptClassifier.Classify");
        Check.Sequence(["Broken.Payment"], summary.Failed, "final failures", "AttemptClassifier.Classify");
        Check.Sequence(["Skipped.Legacy"], summary.Skipped, "skipped tests", "AttemptClassifier.Classify");
    }
}

public static class Step6
{
    public static void Run()
    {
        var mergedHold = new MergedReport(8, 2, 1, [
            new("1", "Order.A", "Failed", "Timeout at 2027-01-02T01:00:00Z db:5432", "00-11111111111111111111111111111111-00f067aa0ba902b7-01", 100),
            new("2", "Order.B", "Failed", "Timeout at 2027-01-02T01:00:05Z db:5433", "00-22222222222222222222222222222222-00f067aa0ba902b7-01", 110)
        ], []);
        var attemptsHold = new AttemptSummary(["T1", "T2", "T3", "T4", "T5", "T6", "T7"], ["Flake.One"], ["Order.A", "Order.B"], ["Old.Skip"]);

        var summary = ReleaseSummary.Build(mergedHold, attemptsHold, 12);
        var lines = summary.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Check.Equal(5, lines.Length, "exactly 5 non-empty lines", "ReleaseSummary.Build");
        Check.That(lines[0].StartsWith("Status: HOLD"), "line 1 starts with Status: HOLD", lines[0], "ReleaseSummary.Build");
        Check.That(lines[1].Contains("DROP >5%"), "line 2 flags DROP >5% for 10/12 (-16.7%)", lines[1], "ReleaseSummary.Build");
        Check.That(lines[2].Contains("first-attempt=7") && lines[2].Contains("after-retry=1"), "line 3 reports first-attempt and retry counts", lines[2], "ReleaseSummary.Build");
        Check.That(lines[3].Contains("Timeout at <ts> db:<port> (2)"), "line 4 reports top failure cluster and count", lines[3], "ReleaseSummary.Build");
        Check.That(lines[4].Contains("11111111111111111111111111111111") && lines[4].Contains("22222222222222222222222222222222"), "line 5 lists trace IDs", lines[4], "ReleaseSummary.Build");

        // Green run with 6% drop must still be HOLD and flag DROP >5%.
        var mergedDrop = new MergedReport(94, 0, 6, [], []);
        var dropSummary = ReleaseSummary.Build(mergedDrop, new AttemptSummary(Enumerable.Range(0, 94).Select(i => $"T{i}").ToArray(), [], [], []), 100);
        var dropLines = dropSummary.Split('\n');
        Check.Equal(5, dropLines.Length, "5 lines for drop-only HOLD", "ReleaseSummary.Build");
        Check.That(dropLines[0].StartsWith("Status: HOLD"), "HOLD when executed drops >5% even with 0 failures", dropLines[0], "ReleaseSummary.Build");
        Check.That(dropLines[1].Contains("DROP >5%"), "DROP >5% flag for 94/100", dropLines[1], "ReleaseSummary.Build");

        // Green run with 5% exact drop (not > 5%) and 1 flake -> CAUTION, no DROP flag.
        var mergedCaution = new MergedReport(95, 0, 5, [], []);
        var cautionLines = ReleaseSummary.Build(mergedCaution, new AttemptSummary(Enumerable.Range(0, 94).Select(i => $"T{i}").ToArray(), ["Flake.X"], [], []), 100).Split('\n');
        Check.That(cautionLines[0].StartsWith("Status: CAUTION"), "CAUTION for 0 failures, <=5% drop, and 1 flake", cautionLines[0], "ReleaseSummary.Build");
        Check.That(!cautionLines[1].Contains("DROP >5%"), "no DROP >5% flag at exact 5.0% boundary", cautionLines[1], "ReleaseSummary.Build");

        // Clean run -> GO.
        var mergedGo = new MergedReport(100, 0, 0, [], []);
        var goLines = ReleaseSummary.Build(mergedGo, new AttemptSummary(Enumerable.Range(0, 100).Select(i => $"T{i}").ToArray(), [], [], []), 100).Split('\n');
        Check.That(goLines[0].StartsWith("Status: GO"), "GO for clean run", goLines[0], "ReleaseSummary.Build");
    }
}
