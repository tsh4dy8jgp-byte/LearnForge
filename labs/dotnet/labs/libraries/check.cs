using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using Labs.Checks;

/// <summary>Runs the real dotnet commands on a copy of the learner's files, with packages that the check makes itself.</summary>
public static class Tool
{
    public static (int Code, string Text) Dotnet(string folder, string arguments, params (string Name, string Value)[] environment)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!, arguments) { WorkingDirectory = Path.GetFullPath(folder), RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var name in new[] { "CI", "GITHUB_ACTIONS", "TF_BUILD", "BuildNumber", "PublicRelease", "Version" }) start.Environment.Remove(name);
        start.Environment["DOTNET_NOLOGO"] = "1";
        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        start.Environment["UseSharedCompilation"] = "false";
        // Our invented packages must not get into the real package folder of this computer. Reading from there is fine.
        var real = Environment.GetEnvironmentVariable("NUGET_PACKAGES") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        start.Environment["NUGET_PACKAGES"] = Path.GetFullPath("packages");
        if (Directory.Exists(real)) start.Environment["RestoreAdditionalProjectFallbackFolders"] = real;
        foreach (var (name, value) in environment) start.Environment[name] = value;
        using var process = Process.Start(start)!;
        var errors = process.StandardError.ReadToEndAsync();
        var text = process.StandardOutput.ReadToEnd() + errors.Result;
        process.WaitForExit();
        return (process.ExitCode, text);
    }

    /// <summary>The first error of a build as one line, without the path.</summary>
    public static string Problem(string text) =>
        text.Split('\n').FirstOrDefault(l => l.Contains("error")) is { } line ? line[line.IndexOf("error")..].Split(" [")[0].Trim() : text.Trim();

    public static JsonElement Evaluate(string project, string what, params (string, string)[] environment)
    {
        var (code, text) = Dotnet(".", $"msbuild {project} {what}", environment);
        if (code != 0) Check.Fail($"{project} can be read", Problem(text), project);
        return JsonDocument.Parse(text).RootElement;
    }

    public static void Feeds()
    {
        Package("feeds/company", "Shop.TestKit", "1.2.0");
        Package("feeds/public", "Shop.TestKit", "9.9.9");
        Package("feeds/public", "OpenAssertions", "2.1.0");
        Package("feeds/public", "OpenAssertions", "2.2.0");
        Package("feeds/public", "OpenAnalyzers", "1.0.0");
    }

    private static void Package(string feed, string id, string version)
    {
        Directory.CreateDirectory(feed);
        using var zip = ZipFile.Open(Path.Combine(feed, $"{id}.{version}.nupkg"), ZipArchiveMode.Create);
        using (var spec = new StreamWriter(zip.CreateEntry(id + ".nuspec").Open()))
            spec.Write($"<package><metadata><id>{id}</id><version>{version}</version><authors>lab</authors><description>lab</description></metadata></package>");
        zip.CreateEntry("lib/net10.0/_._").Open().Dispose();
    }

    public static (string Id, string Version, string Restored) Consumer(string version, string id = "Shop.TestKit")
    {
        Directory.CreateDirectory("consumer");
        File.WriteAllText("consumer/Directory.Packages.props", "<Project />");
        File.WriteAllText("consumer/consumer.csproj", $"""<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="{id}" Version="{version}" /></ItemGroup></Project>""");
        var (code, text) = Dotnet("consumer", "restore");
        if (code != 0) Check.Fail($"a project can restore {id}", Problem(text), "nuget.config");
        var assets = JsonDocument.Parse(File.ReadAllText("consumer/obj/project.assets.json")).RootElement.GetProperty("libraries");
        return (id, version, assets.EnumerateObject().First(l => l.Name.StartsWith(id + "/")).Name.Split('/')[1]);
    }

    /// <summary>Packs the library and returns the path of the package.</summary>
    public static string Pack(string options = "")
    {
        if (!Directory.Exists("feeds")) Feeds();
        if (Directory.Exists("out")) Directory.Delete("out", true);
        var (code, text) = Dotnet("TestKit", $"pack -o ../out {options}");
        if (code != 0) Check.Fail("dotnet pack makes a package", Problem(text), "TestKit/TestKit.csproj");
        return Directory.GetFiles("out", "*.nupkg").Single();
    }

    public static XElement Metadata(string package)
    {
        using var zip = ZipFile.OpenRead(package);
        using var stream = zip.Entries.Single(e => e.FullName.EndsWith(".nuspec")).Open();
        return XDocument.Load(stream).Root!.Elements().First();
    }

    public static string? Of(this XElement metadata, string name) => metadata.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value;
}

public static class Step1
{
    public static void Run()
    {
        var values = Tool.Evaluate("TestKit/TestKit.csproj", "-getProperty:PackageId,VersionPrefix,Description").GetProperty("Properties");
        Check.Equal("Shop.TestKit", values.GetProperty("PackageId").GetString(), "PackageId", "TestKit.csproj");
        Check.Equal("1.2.0", values.GetProperty("VersionPrefix").GetString(), "VersionPrefix", "TestKit.csproj");
        Check.That(values.GetProperty("Description").GetString() is { Length: > 10 } and not "Package Description", "a description of the package", Check.Show(values.GetProperty("Description").GetString()), "TestKit.csproj: Description");
    }
}

public static class Step2
{
    public static void Run()
    {
        var answer = Tool.Evaluate("TestKit/TestKit.csproj", "-getProperty:ManagePackageVersionsCentrally -getItem:PackageVersion");
        Check.Equal("true", answer.GetProperty("Properties").GetProperty("ManagePackageVersionsCentrally").GetString()!.ToLowerInvariant(), "ManagePackageVersionsCentrally", "Directory.Packages.props");
        var versions = answer.GetProperty("Items").GetProperty("PackageVersion").EnumerateArray().Select(i => $"{i.GetProperty("Identity").GetString()} {(i.TryGetProperty("Version", out var v) ? v.GetString() : "without a version")}");
        Check.Sequence(["OpenAnalyzers 1.0.0", "OpenAssertions 2.1.0"], versions.Order(StringComparer.Ordinal), "the central versions", "Directory.Packages.props: PackageVersion");
    }
}

public static class Step3
{
    public static void Run()
    {
        Tool.Feeds();
        Check.Equal("1.2.0", Tool.Consumer("*").Restored, "the version of Shop.TestKit that a project gets, while a stranger has put 9.9.9 on the public feed", "nuget.config: packageSourceMapping");
        Directory.Delete("consumer", true);
        Check.Equal("2.2.0", Tool.Consumer("*", "OpenAssertions").Restored, "the version of OpenAssertions from the public feed", "nuget.config: packageSourceMapping");
    }
}

public static class Step4
{
    public static void Run()
    {
        var dependencies = Tool.Metadata(Tool.Pack()).Descendants().Where(e => e.Name.LocalName == "dependency").Select(e => $"{e.Attribute("id")!.Value} {e.Attribute("version")!.Value}").ToArray();
        Check.Sequence(["OpenAssertions 2.1.0"], dependencies, "the dependencies that the package hands on", "TestKit.csproj: PrivateAssets");
    }
}

public static class Step5
{
    public static void Run()
    {
        Tool.Feeds();
        var (code, text) = Tool.Dotnet("TestKit", "restore");
        if (code != 0) Check.Fail("a restore on your computer works", Tool.Problem(text), "TestKit.csproj");
        Check.That(File.Exists("TestKit/packages.lock.json"), "a lock file after a restore", "none", "TestKit.csproj: RestorePackagesWithLockFile");
        (code, text) = Tool.Dotnet("TestKit", "restore", ("CI", "true"));
        Check.That(code == 0, "a restore on the build server works when nothing has changed", Tool.Problem(text), "TestKit.csproj");
        File.WriteAllText("Directory.Packages.props", File.ReadAllText("Directory.Packages.props").Replace("2.1.0", "2.2.0"));
        (code, text) = Tool.Dotnet("TestKit", "restore", ("CI", "true"));
        Check.That(code != 0 && text.Contains("NU1004"), "the build server refuses a version that is not in the lock file", code == 0 ? "the restore takes the other version" : Tool.Problem(text), "TestKit.csproj: RestoreLockedMode");
        (code, text) = Tool.Dotnet("TestKit", "restore");
        Check.That(code == 0, "your own computer may still update the lock file", Tool.Problem(text), "TestKit.csproj: locked mode only when CI is true");
    }
}

public static class Step6
{
    public static void Run()
    {
        string[] api = ["string Names.Unique(string)", "void Retry.Run(Action)"];
        Check.Equal("1.2.4", Versions.Next("1.2.3", api, api), "1.2.3 without a change", "Next");
        Check.Equal("1.3.0", Versions.Next("1.2.3", api, [.. api, "void Retry.Stop()"]), "1.2.3 with a new member", "Next");
        Check.Equal("2.0.0", Versions.Next("1.2.3", api, [api[0]]), "1.2.3 without an old member", "Next");
        Check.Equal("2.0.0", Versions.Next("1.2.3", api, [api[0], "void Retry.Run(Action, int)"]), "1.2.3 with another signature", "Next: a changed member is a removed one and a new one");
        Check.Equal("0.5.0", Versions.Next("0.4.1", api, [api[0]]), "0.4.1 without an old member", "Next: before 1.0.0");
        Check.Equal("0.4.2", Versions.Next("0.4.1", api, [.. api, "x"]), "0.4.1 with a new member", "Next: before 1.0.0");
    }
}

public static class Step7
{
    public static void Run()
    {
        Tool.Feeds();
        foreach (var (options, version) in new[] { ("", "1.2.0-preview.0"), ("-p:BuildNumber=57", "1.2.0-preview.57"), ("-p:PublicRelease=true", "1.2.0") })
            Check.Equal(version, Tool.Dotnet(".", $"msbuild TestKit/TestKit.csproj -getProperty:PackageVersion {options}").Text.Trim(), $"the version with \"dotnet pack {options}\"".Replace(" \"", "\""), "TestKit.csproj: VersionSuffix");
        var package = Tool.Pack("-p:BuildNumber=57");
        var metadata = Tool.Metadata(package);
        string[] files;
        using (var zip = ZipFile.OpenRead(package)) files = zip.Entries.Select(e => e.FullName).ToArray();
        Check.That(files.Contains("README.md"), "README.md in the package", string.Join(", ", files.Where(f => !f.StartsWith("_rels") && !f.StartsWith("package/"))), "TestKit.csproj: None with Pack");
        Check.Equal("README.md", metadata.Of("readme"), "the readme that the page of the package shows", "TestKit.csproj: PackageReadmeFile");
        Check.Equal("MIT", metadata.Of("license"), "the licence", "TestKit.csproj: PackageLicenseExpression");
        Check.That(files.Any(f => f.StartsWith("lib/net10.0/") && f.EndsWith(".xml")), "the comments of the code as an XML file beside the library", "none", "TestKit.csproj: GenerateDocumentationFile");
        Check.Equal(1, Directory.GetFiles("out", "*.snupkg").Length, "the number of symbol packages", "TestKit.csproj: IncludeSymbols and SymbolPackageFormat");

        // A colleague uses the package. Only the package, not our source.
        foreach (var file in Directory.GetFiles("feeds/company")) File.Delete(file);
        File.Copy(package, Path.Combine("feeds/company", Path.GetFileName(package)));
        Directory.CreateDirectory("consumer");
        File.WriteAllText("consumer/Directory.Packages.props", "<Project />");
        File.WriteAllText("consumer/consumer.csproj", """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><RollForward>Major</RollForward><UseAppHost>false</UseAppHost></PropertyGroup><ItemGroup><PackageReference Include="Shop.TestKit" Version="1.2.0-preview.57" /></ItemGroup></Project>""");
        File.WriteAllText("consumer/Program.cs", "Console.WriteLine(Shop.TestKit.Names.Unique(\"user\"));");
        var (code, text) = Tool.Dotnet("consumer", "run");
        Check.That(code == 0 && text.Contains("user-"), "a program that uses your package runs", Tool.Problem(text), "TestKit.csproj");
    }
}
