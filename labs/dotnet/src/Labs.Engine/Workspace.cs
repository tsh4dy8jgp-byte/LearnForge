using System.Security.Cryptography;

namespace Labs.Engine;

/// <summary>The learner's files. Starting a lab never overwrites them; starting again keeps the old ones.</summary>
public sealed class Workspace(Kit kit)
{
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <!-- For your editor. "lab check" compiles the .cs files itself and does not need this file. -->
          <Import Project="PACKAGES" />
        </Project>
        """;

    public bool Started(Lab lab) => Directory.Exists(kit.WorkOf(lab));

    /// <summary>Returns the files that were written.</summary>
    public IReadOnlyList<string> Start(Lab lab, bool again = false)
    {
        var target = kit.WorkOf(lab);
        if (again && Directory.Exists(target))
        {
            var old = target + ".old";
            var stamped = $"{target}.old-{DateTime.Now:yyyyMMdd-HHmmss-fff}";
            // Two starts can share a millisecond.
            for (var i = 1; Directory.Exists(old); i++) old = i == 1 ? stamped : $"{stamped}-{i}";
            Directory.Move(target, old);
            foreach (var build in new[] { "bin", "obj" }.Select(name => Path.Combine(old, name)).Where(Directory.Exists)) Directory.Delete(build, recursive: true);
        }
        return StartIn(lab, target);
    }

    public IReadOnlyList<string> StartIn(Lab lab, string target)
    {
        var written = WriteStarter(lab, target);
        var project = Path.Combine(target, lab.Name + ".csproj");
        var packages = Path.GetRelativePath(target, Path.Combine(kit.Root, "src", "LabPackages.props")).Replace('\\', '/');
        // A lab about project files brings its own.
        if (!File.Exists(project) && !written.Any(f => f.EndsWith(".csproj"))) File.WriteAllText(project, Project.Replace("PACKAGES", packages));
        return written;
    }

    public static IReadOnlyList<string> WriteStarter(Lab lab, string target) => Write(lab, target, (text, file) => Markers.Starter(text, file));

    public static IReadOnlyList<string> WriteSolution(Lab lab, string target) => Write(lab, target, (text, _) => Markers.Solution(text));

    private static List<string> Write(Lab lab, string target, Func<string, string, string> change)
    {
        Directory.CreateDirectory(target);
        var written = new List<string>();
        foreach (var source in Directory.EnumerateFiles(lab.SolutionFolder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(lab.SolutionFolder, source);
            var destination = Path.Combine(target, relative);
            if (File.Exists(destination)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.WriteAllText(destination, change(File.ReadAllText(source), relative));
            written.Add(relative.Replace('\\', '/'));
        }
        return written;
    }

    /// <summary>The learner's files, without what an editor or a build adds.</summary>
    public static IEnumerable<string> Files(string folder) =>
        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(folder, f).Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj" || part.StartsWith('.')))
            .Where(f => !f.EndsWith('~') && !(f.EndsWith(".csproj") && Path.GetDirectoryName(f) == Path.TrimEndingDirectorySeparator(folder)))
            .Order(StringComparer.Ordinal);

    /// <summary>Changes whenever a file is saved with other contents. Null while an editor is still writing.</summary>
    public static string? Fingerprint(string folder)
    {
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            foreach (var file in Files(folder))
            {
                hash.AppendData(System.Text.Encoding.UTF8.GetBytes(file));
                hash.AppendData(File.ReadAllBytes(file));
            }
            return Convert.ToHexString(hash.GetHashAndReset());
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }
}
