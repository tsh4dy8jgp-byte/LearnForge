using System.Text.RegularExpressions;

public enum AssertionIssueKind
{
    AlwaysPass,
    SelfComparison,
    MissingAssertion,
    CopiedBuggyConstant
}

public sealed record AssertionIssue(AssertionIssueKind Kind, string Detail);

/// <summary>Detects tautological, hollow, or buggy-constant assertions in AI-generated tests.</summary>
public static class AssertionAudit
{
    private static readonly Regex BlockComment = new(@"/\*.*?\*/", RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex LineComment = new(@"//[^\r\n]*", RegexOptions.Compiled);
    private static readonly Regex AssertCall = new(@"\bAssert\s*\.", RegexOptions.Compiled);
    private static readonly Regex AlwaysPassPattern = new(@"\bAssert\s*\.\s*Pass\s*\(|\bAssert\s*\.\s*That\s*\(\s*true\s*,\s*Is\s*\.\s*True\s*\)", RegexOptions.Compiled);
    private static readonly Regex SelfComparisonPattern = new(@"\bAssert\s*\.\s*That\s*\(\s*([A-Za-z_][A-Za-z0-9_]*)\s*,\s*Is\s*\.\s*EqualTo\s*\(\s*\1\s*\)\s*\)|\bAssert\s*\.\s*AreEqual\s*\(\s*([A-Za-z_][A-Za-z0-9_]*)\s*,\s*\2\s*\)|\b([A-Za-z_][A-Za-z0-9_]*)\s*==\s*\3\b", RegexOptions.Compiled);
    private static readonly Regex ExpectedConstantPattern = new(@"(?:Is\s*\.\s*EqualTo\s*\(\s*(-?[\d_]+)\s*\)|Assert\s*\.\s*AreEqual\s*\(\s*(-?[\d_]+)\s*,)", RegexOptions.Compiled);

    public static AssertionIssue[] Inspect(string snippet, IReadOnlySet<int> buggyConstants)
    {
        // lab:begin Step 3: detect AlwaysPass, SelfComparison, MissingAssertion, and CopiedBuggyConstant.
        // lab:give return [];
        var clean = LineComment.Replace(BlockComment.Replace(snippet, " "), " ");
        var issues = new List<AssertionIssue>();

        var hasAssert = AssertCall.IsMatch(clean);
        if (!hasAssert)
        {
            issues.Add(new(AssertionIssueKind.MissingAssertion, "no Assert call found"));
            return issues.ToArray();
        }

        if (AlwaysPassPattern.IsMatch(clean))
            issues.Add(new(AssertionIssueKind.AlwaysPass, "test always passes"));

        if (SelfComparisonPattern.IsMatch(clean))
            issues.Add(new(AssertionIssueKind.SelfComparison, "compares a value to itself"));

        foreach (Match match in ExpectedConstantPattern.Matches(clean))
        {
            var raw = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
            raw = raw.Replace("_", "");
            if (int.TryParse(raw, out var value) && buggyConstants.Contains(value))
                issues.Add(new(AssertionIssueKind.CopiedBuggyConstant, $"copied buggy constant {value}"));
        }

        return issues.ToArray();
        // lab:end
    }
}
