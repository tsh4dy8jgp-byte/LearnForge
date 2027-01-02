using System.Security.Cryptography;
using System.Text;
using LearnForge.Core;

if (args.Length == 0 || args[0] is "help" or "--help")
{
    Console.WriteLine("LearnForge content compiler\n  check <source.json> [--watch] [--json]\n  lint <source.json> [--json] [--strict]\n  build <source.json> --out <directory>\n  diff <before.json> <after.json>\n  init <source.json> [--profile course|exam|hybrid|flashcards]\n  export-flashcards <source.json> --format apkg|text|pdf --out <directory> [--paper a4|letter] [--mode duplex|foldable] [--binding long|short] [--deck id] [--objective id] [--tag id] [--offset-x mm] [--offset-y mm]\nSources are packs, {templates, pack} wrappers or compact \"format\": \"exam/1\" exams; check also reads *.design.json files; see docs/authoring.md.");
    return 0;
}
try
{
    if (args.Length < 2) throw new ArgumentException("Supply a source file.");
    var command = args[0]; var path = Path.GetFullPath(args[1]);
    if (command == "init")
    {
        if (File.Exists(path)) throw new ArgumentException("Destination already exists.");
        var profileIndex = Array.IndexOf(args, "--profile");
        var profile = ProductProfile.Hybrid;
        if (profileIndex >= 0 && (profileIndex + 1 >= args.Length ||
            !Enum.TryParse(args[profileIndex + 1], true, out profile) || !Enum.IsDefined(profile)))
            throw new ArgumentException("Use --profile course, exam, hybrid or flashcards.");
        var pack = PackStarter.Create(profile);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, Json.Write(pack));
        Console.WriteLine($"Created {path}"); return 0;
    }
    Compilation Compile(string file) => ContentEngine.Compile(File.ReadAllText(file));
    void Report(Compilation c)
    {
        if (args.Contains("--json")) Console.WriteLine(Json.Write(new { c.Success, c.Hash, c.Diagnostics }));
        else if (c.Success) Console.WriteLine($"PASS {c.Pack!.Id}@{c.Pack.Version}: {c.Pack.Lessons.Length} lessons, {c.Pack.Questions.Length} questions, {c.Pack.Objectives.Length} objectives.");
        else foreach (var d in c.Diagnostics) Console.Error.WriteLine($"{d.Code} {d.Path}: {d.Message}");
    }
    if (command == "check" && args.Contains("--watch"))
    {
        Console.WriteLine("Watching this source file. Ctrl+C to stop.");
        var last = "";
        while (true)
        {
            var source = await File.ReadAllTextAsync(path);
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
            if (hash != last) { Report(ContentEngine.Compile(source)); last = hash; }
            await Task.Delay(400);
        }
    }
    if (command == "lint")
    {
        // Quality warnings flag likely giveaways; they never fail a compile, so only --strict turns them into a failing exit code.
        var linted = Compile(path);
        var warnings = linted.Success ? ContentLinter.Lint(linted.Pack!) : [];
        if (args.Contains("--json")) Console.WriteLine(Json.Write(new { linted.Success, linted.Hash, linted.Diagnostics, Warnings = warnings }));
        else
        {
            Report(linted);
            foreach (var w in warnings) Console.WriteLine($"{w.Code} {w.Path}: {w.Message}");
            if (linted.Success) Console.WriteLine(warnings.Length == 1 ? "1 quality warning." : $"{warnings.Length} quality warnings.");
        }
        return !linted.Success || (args.Contains("--strict") && warnings.Length > 0) ? 1 : 0;
    }
    if (command == "check" && path.EndsWith(".design.json", StringComparison.OrdinalIgnoreCase))
    {
        // A pack beside the design with the same name is used to check the names on its map.
        var design = DesignEngine.Compile(File.ReadAllText(path));
        var sibling = path[..^".design.json".Length] + ".json";
        var problems = design.Success && File.Exists(sibling) && Compile(sibling).Pack is { } drawn ? DesignEngine.ValidateFor(design.Design!, drawn) : design.Diagnostics;
        if (args.Contains("--json")) Console.WriteLine(Json.Write(new { Success = problems.Length == 0, design.Hash, Diagnostics = problems }));
        else if (problems.Length == 0) Console.WriteLine($"PASS design {design.Design!.PackId} revision {design.Design.Revision}: {design.Design.View} view.");
        else foreach (var d in problems) Console.Error.WriteLine($"{d.Code} {d.Path}: {d.Message}");
        return problems.Length == 0 ? 0 : 1;
    }
    var compilation = Compile(path); Report(compilation);
    if (!compilation.Success) return 1;
    var p = compilation.Pack!;
    if (command == "check") return 0;
    if (command == "diff")
    {
        if (args.Length < 3) throw new ArgumentException("Supply the second source file.");
        var other = Compile(args[2]); Report(other); if (!other.Success) return 1;
        var oldItems = p.Questions.ToDictionary(q => q.Id);
        var newItems = other.Pack!.Questions.ToDictionary(q => q.Id);
        Console.WriteLine(Json.Write(new { Added = newItems.Keys.Except(oldItems.Keys), Removed = oldItems.Keys.Except(newItems.Keys),
            Changed = newItems.Keys.Intersect(oldItems.Keys).Where(id => Json.Write(newItems[id]) != Json.Write(oldItems[id])) }));
        return 0;
    }
    if (command == "export-flashcards")
    {
        string? Value(string key)
        {
            var index = Array.IndexOf(args, key);
            if (index < 0) return null;
            if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal)) throw new ArgumentException($"{key} requires a value.");
            return args[index + 1];
        }
        T Choice<T>(string key, T fallback) where T : struct, Enum => Value(key) is { } value
            ? Enum.TryParse<T>(value, true, out var parsed) && Enum.IsDefined(parsed) ? parsed : throw new ArgumentException($"Invalid {key}.") : fallback;
        double Offset(string key) => Value(key) is { } value ? double.Parse(value, System.Globalization.CultureInfo.InvariantCulture) : 0;
        var directory = Path.GetFullPath(Value("--out") ?? throw new ArgumentException("export-flashcards requires --out <directory>."));
        var options = new FlashcardExportOptions(Choice("--format", FlashcardExportFormat.Apkg), Choice("--paper", CardPaper.A4),
            Choice("--mode", CardPrintMode.Duplex), Choice("--binding", CardBinding.Long), Offset("--offset-x"), Offset("--offset-y"), Value("--deck"), Value("--objective"), Value("--tag"));
        var result = await FlashcardExporter.Export(p, options);
        Directory.CreateDirectory(directory);
        var file = Path.Combine(directory, result.FileName);
        if (File.Exists(file)) throw new ArgumentException("Export destination already exists. Use a fresh output directory.");
        await File.WriteAllBytesAsync(file, result.Bytes);
        Console.WriteLine($"Exported {file}"); return 0;
    }
    if (command != "build") throw new ArgumentException("Unknown command. Use --help.");
    var outIndex = Array.IndexOf(args, "--out");
    if (outIndex < 0 || outIndex + 1 >= args.Length) throw new ArgumentException("build requires --out <new-directory>.");
    var destination = Path.GetFullPath(args[outIndex + 1]);
    if (Directory.Exists(destination) && Directory.EnumerateFileSystemEntries(destination).Any()) throw new ArgumentException("Build directory must be empty. Use a fresh release directory.");
    Directory.CreateDirectory(destination);
    var artifacts = new Dictionary<string, string>
    {
        ["delivery.json"] = Json.Write(new { p.SchemaVersion, p.Id, p.Version, p.Title, p.Description, p.License, p.Objectives, p.Lessons,
            p.Scenarios, p.Blueprints, p.Sources, p.Profile, Capabilities = p.Features, p.Goal, p.Network, Flashcards = Flashcards.Expand(p), Questions = p.Questions.Select(DeliveryQuestion.From) }),
        ["grading.private.json"] = Json.Write(p.Questions.ToDictionary(q => q.Id, q => new { q.Grading, q.Explanation, q.CrossCheck })),
        ["pack.private.json"] = ContentEngine.ToSource(p),
        ["validation-report.json"] = Json.Write(new { compilation.Success, compilation.Diagnostics }),
        ["search.json"] = Json.Write(p.Lessons.Select(l => new { l.Id, l.Title, Text = string.Join("\n", l.Blocks.Select(b => string.Join("\n", (b.Rows ?? []).Select(r => string.Join(" | ", r)).Append(b.Text).Concat(b.Passages())))), l.ObjectiveIds }))
    };
    foreach (var (name, contents) in artifacts) await File.WriteAllTextAsync(Path.Combine(destination, name), contents);
    await File.WriteAllTextAsync(Path.Combine(destination, "manifest.json"), Json.Write(new
    {
        Engine = "LearnForge.Content/1", p.Id, p.Version, SourceHash = compilation.Hash,
        Outputs = artifacts.ToDictionary(k => k.Key, v => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(v.Value))))
    }));
    Console.WriteLine($"Built {destination}. Keep *.private.json outside any web root.");
    return 0;
}
catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or FlashcardExportException or FormatException)
{
    Console.Error.WriteLine(e.Message); return 1;
}
