public sealed record TestAttempt(string TestId, string Name, int Attempt, string Outcome);

public sealed record AttemptSummary(
    string[] PassedFirstAttempt,
    string[] PassedAfterRetry,
    string[] Failed,
    string[] Skipped);

/// <summary>Separates clean first-attempt passes from tests that needed a retry.</summary>
public static class AttemptClassifier
{
    public static AttemptSummary Classify(IEnumerable<TestAttempt> attempts)
    {
        // lab:begin Step 5: group attempts by TestId ordered by Attempt; never hide a retried pass inside PassedFirstAttempt.
        // lab:give return new([], [], [], []);
        var firstAttempt = new List<string>();
        var afterRetry = new List<string>();
        var failed = new List<string>();
        var skipped = new List<string>();

        foreach (var group in attempts.GroupBy(a => a.TestId, StringComparer.OrdinalIgnoreCase))
        {
            var ordered = group.OrderBy(a => a.Attempt).ToArray();
            var final = ordered[^1];
            var name = final.Name;

            if (final.Outcome.Equals("Passed", StringComparison.OrdinalIgnoreCase))
            {
                if (ordered[0].Outcome.Equals("Passed", StringComparison.OrdinalIgnoreCase))
                    firstAttempt.Add(name);
                else
                    afterRetry.Add(name);
            }
            else if (final.Outcome.Equals("Failed", StringComparison.OrdinalIgnoreCase))
            {
                failed.Add(name);
            }
            else
            {
                skipped.Add(name);
            }
        }

        return new(
            firstAttempt.Order(StringComparer.Ordinal).ToArray(),
            afterRetry.Order(StringComparer.Ordinal).ToArray(),
            failed.Order(StringComparer.Ordinal).ToArray(),
            skipped.Order(StringComparer.Ordinal).ToArray());
        // lab:end
    }
}
