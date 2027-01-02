public sealed record MergedReport(
    int Passed,
    int Failed,
    int Skipped,
    TestRecord[] Results,
    string[] DuplicateTestIds);

/// <summary>Merges shard reports accurately while flagging duplicate TestIds across shards.</summary>
public static class ShardMerger
{
    public static MergedReport Merge(IEnumerable<TrxReport> shards)
    {
        // lab:begin Step 2: merge all shards, count each unique TestId once, and record duplicate TestIds sorted ascending.
        // lab:give return new(0, 0, 0, [], []);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var duplicates = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var unique = new List<TestRecord>();
        int passed = 0, failed = 0, skipped = 0;

        foreach (var shard in shards)
        {
            foreach (var record in shard.Results)
            {
                if (!seen.Add(record.TestId))
                {
                    duplicates.Add(record.TestId);
                    continue;
                }

                unique.Add(record);
                switch (record.Outcome.ToLowerInvariant())
                {
                    case "passed": passed++; break;
                    case "failed": failed++; break;
                    case "notexecuted" or "skipped" or "inconclusive": skipped++; break;
                }
            }
        }

        return new(passed, failed, skipped, unique.ToArray(), duplicates.ToArray());
        // lab:end
    }
}
