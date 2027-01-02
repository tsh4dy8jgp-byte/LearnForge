using System.Text.RegularExpressions;

/// <summary>Flags method calls in AI-generated C# snippets that are not in the allowed member set.</summary>
public static class ApiGuard
{
    private static readonly Regex BlockComment = new(@"/\*.*?\*/", RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex LineComment = new(@"//[^\r\n]*", RegexOptions.Compiled);
    private static readonly Regex StringLiteral = new(@"""(?:\\.|[^""\\])*""", RegexOptions.Compiled);
    private static readonly Regex MemberCall = new(@"\.([A-Za-z_][A-Za-z0-9_]*)\s*\(", RegexOptions.Compiled);

    public static string[] FindUnknownCalls(string snippet, IReadOnlySet<string> allowedMembers)
    {
        // lab:begin Step 2: strip comments and string literals, extract member method calls, and return unknown names sorted ascending.
        // lab:give return [];
        var clean = BlockComment.Replace(snippet, " ");
        clean = LineComment.Replace(clean, " ");
        clean = StringLiteral.Replace(clean, "\"\"");

        var unknown = new SortedSet<string>(StringComparer.Ordinal);
        foreach (Match match in MemberCall.Matches(clean))
        {
            var member = match.Groups[1].Value;
            if (!allowedMembers.Contains(member))
                unknown.Add(member);
        }

        return unknown.ToArray();
        // lab:end
    }
}
