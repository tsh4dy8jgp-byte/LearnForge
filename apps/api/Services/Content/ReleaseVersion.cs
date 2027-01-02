namespace LearnForge.Api.Services.Content;

// The highest version of a pack is live, so one near the largest number would shut out every later release.
// A limited step in the major version always leaves room. Older versions pass, because they never become live.
public static class ReleaseVersion
{
    public const int MaxMajorStep = 10_000;

    // Null when the version may be stored. The live version is the newest stored one, or null for a new pack.
    public static string? Problem(string? live, string version)
    {
        var highest = (live is null ? 0 : Version.Parse(live).Major) + (long)MaxMajorStep;
        return Version.Parse(version).Major <= highest ? null : $"Version {version} is too far above the live one. Use a major version up to {highest}.";
    }
}
