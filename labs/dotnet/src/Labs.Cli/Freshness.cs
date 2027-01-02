using Labs.Engine;

namespace Labs.Cli;

/// <summary>Notices that the kit's source is newer than the built program, for example after git pull.</summary>
internal static class Freshness
{
    /// <summary>The launchers build and start again when they see this exit code.</summary>
    public const int Rebuild = 75;

    public static bool IsStale(Kit kit)
    {
        var built = File.GetLastWriteTimeUtc(Path.Combine(kit.Root, "src", "Labs.Cli", "bin", "Release", "net10.0", "Labs.Cli.dll"));
        var stamp = Path.Combine(kit.Root, "src", "Labs.Cli", "obj", "built-for.txt");
        var sources = Directory.EnumerateFiles(Path.Combine(kit.Root, "src"), "*", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Concat(Directory.EnumerateFiles(kit.Root, "Directory.*")).Order(StringComparer.Ordinal).ToArray();
        var newest = sources.Max(File.GetLastWriteTimeUtc);
        if (newest <= built) return false;
        // MSBuild leaves the program alone when a newer file has the same contents, so one rebuild per state is enough.
        var state = string.Join("\n", sources.Select(f => $"{f} {File.GetLastWriteTimeUtc(f).Ticks}"));
        if (File.Exists(stamp) && File.ReadAllText(stamp) == state) return false;
        File.WriteAllText(stamp, state);
        return true;
    }
}
