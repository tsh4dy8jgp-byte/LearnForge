using System.Text.RegularExpressions;

public sealed record DiffFinding(string Removed, string Added, string Reason);

/// <summary>Detects PR diffs where an AI assistant repaired a red test by weakening an assertion.</summary>
public static class DiffGuard
{
    private static readonly Regex AssertStart = new(@"\bAssert\s*\.", RegexOptions.Compiled);
    private static readonly Regex ExactMatcher = new(@"Is\s*\.\s*EqualTo\s*\(", RegexOptions.Compiled);
    private static readonly Regex WeakerMatcher = new(@"Is\s*\.\s*(GreaterThan|GreaterThanOrEqualTo|LessThan|LessThanOrEqualTo|InstanceOf)\b|Is\s*\.\s*Not\s*\.\s*Null\b", RegexOptions.Compiled);

    public static DiffFinding[] FindWeakenedAssertions(string unifiedDiff)
    {
        // lab:begin Step 5: compare removed and added Assert lines and flag weakened matchers, Assert.Pass replacements, or deleted assertions.
        // lab:give return [];
        var removedLines = new List<string>();
        var addedLines = new List<string>();

        foreach (var raw in unifiedDiff.ReplaceLineEndings("\n").Split('\n'))
        {
            if (raw.StartsWith('-') && !raw.StartsWith("---"))
                removedLines.Add(raw[1..].Trim());
            else if (raw.StartsWith('+') && !raw.StartsWith("+++"))
                addedLines.Add(raw[1..].Trim());
        }

        var findings = new List<DiffFinding>();
        var removedAsserts = removedLines.Where(l => AssertStart.IsMatch(l)).ToArray();
        var addedAsserts = addedLines.Where(l => AssertStart.IsMatch(l)).ToArray();

        for (var i = 0; i < removedAsserts.Length; i++)
        {
            var removed = removedAsserts[i];
            if (i >= addedAsserts.Length)
            {
                findings.Add(new(removed, "", "assertion deleted without replacement"));
                continue;
            }

            var added = addedAsserts[i];
            if (added.Contains("Assert.Pass(", StringComparison.Ordinal))
            {
                findings.Add(new(removed, added, "assertion weakened to Assert.Pass"));
            }
            else if (ExactMatcher.IsMatch(removed) && !ExactMatcher.IsMatch(added))
            {
                if (WeakerMatcher.IsMatch(added))
                    findings.Add(new(removed, added, "exact assertion weakened to a looser matcher"));
            }
        }

        return findings.ToArray();
        // lab:end
    }
}
