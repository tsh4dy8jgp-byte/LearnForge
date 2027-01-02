public static class Versions
{
    /// <summary>
    /// The next version number by the rules of semantic versioning. Both lists hold the public members as text, such as "string Names.Unique(string)".
    /// A member that is gone or different breaks callers: 1.2.3 becomes 2.0.0. Only new members: 1.3.0. No difference: 1.2.4.
    /// Before 1.0.0 a break raises the second number only: 0.4.1 becomes 0.5.0. New members raise the third one there.
    /// </summary>
    public static string Next(string current, string[] before, string[] now)
    {
        // lab:begin Step 6: a changed member is gone in its old form.
        var version = Version.Parse(current);
        var breaks = before.Except(now).Any();
        var adds = now.Except(before).Any();
        return (version.Major, breaks, adds) switch
        {
            (0, true, _) => $"0.{version.Minor + 1}.0",
            (0, _, _) => $"0.{version.Minor}.{version.Build + 1}",
            (_, true, _) => $"{version.Major + 1}.0.0",
            (_, _, true) => $"{version.Major}.{version.Minor + 1}.0",
            _ => $"{version.Major}.{version.Minor}.{version.Build + 1}",
        };
        // lab:end
    }
}
