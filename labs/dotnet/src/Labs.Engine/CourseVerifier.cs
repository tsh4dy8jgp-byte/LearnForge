using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Labs.Engine;

/// <summary>
/// For authors: runs the code of the pack again and compares it with what the pack claims.
/// A C# block that ends with "// Output" must print exactly that. A block that starts with "// Does not compile: CS0000" must
/// give that error. One that starts with "// Fragment" is not checked, and is counted. Every other C# block needs a runnable probe.
/// Keys of "What does this print?" come from the program. What other questions claim about their code is in course-evidence.json.
/// A cross-check runs every combination of its choices in experiments/ID.cs, and compares the result with its table of outcomes.
/// </summary>
public sealed class CourseVerifier(Kit kit)
{
    private const string Output = "\n\n// Output\n";
    private const string Fails = "// Does not compile: ";
    private readonly RunnerLocation runner = new(kit);

    public async Task<(int Checked, int Diagnostics, int Fragments, IReadOnlyList<string> Problems)> Verify(string packFile, string evidenceFile)
    {
        var pack = JsonNode.Parse(await File.ReadAllTextAsync(packFile))!;
        var evidence = JsonSerializer.Deserialize<Dictionary<string, CodeEvidence>>(await File.ReadAllTextAsync(evidenceFile), Kit.Json)!;
        var problems = new ConcurrentBag<string>();
        var jobs = new List<(string Name, string Code, CodeEvidence Claim)>();
        var fragments = 0;
        var used = new HashSet<string>();
        foreach (var lesson in pack["lessons"]!.AsArray())
            foreach (var block in lesson!["blocks"]!.AsArray())
            {
                if (block!["walk"] is { } walk)
                    foreach (var run in walk["cases"]!.AsArray())
                    {
                        var source = (string)(run!["source"] ?? walk["code"]!["source"])!;
                        var expected = (string?)run["steps"]!.AsArray().Last()!["output"];
                        var name = $"{lesson["id"]}: {run["title"]}";
                        if (expected is null) problems.Add($"{name}: supply the cumulative output on the final step");
                        else jobs.Add((name, Literal(source), new(Prints: expected)));
                    }
                if (block["beside"] is { } beside)
                {
                    var id = $"{lesson["id"]}/{block["title"]}";
                    if (!evidence.TryGetValue(id, out var claim) || claim.Prints is null)
                        problems.Add($"{id}: supply the expected output in course-evidence.json");
                    else
                    {
                        used.Add(id);
                        jobs.Add((id, Literal((string)beside["code"]!["source"]!), claim));
                    }
                }
            }

        foreach (var lesson in pack["lessons"]!.AsArray())
            foreach (var block in lesson!["blocks"]!.AsArray().Where(b => (string)b!["kind"]! == "code"))
            {
                var text = Literal((string)block!["text"]!);
                var name = $"{lesson["id"]}: {block["title"] ?? text[..Math.Min(40, text.Length)]}";
                if (!LooksLikeCSharp(text)) { if (text.Contains("// Output")) problems.Add($"{name}: has an output but does not look like C#"); continue; }
                if (text.StartsWith("// Fragment")) { fragments++; continue; }
                if (text.StartsWith(Fails)) { jobs.Add((name, text, new(Error: text[Fails.Length..].Split('\n')[0].Split(' ')[0]))); continue; }
                var parts = text.Split(Output);
                var id = $"{lesson["id"]}/{block["title"]}";
                if (parts.Length == 2) jobs.Add((name, parts[0], new(Prints: parts[1])));
                else if (evidence.TryGetValue(id, out var claim))
                {
                    used.Add(id);
                    jobs.Add((name, claim.Before + text + claim.After, claim));
                }
                else problems.Add($"{id}: add a runtime check to course-evidence.json");
            }

        foreach (var question in pack["questions"]!.AsArray().Where(q => (string?)q!["code"]?["language"] == "csharp"))
        {
            var id = (string)question!["id"]!;
            var code = Literal((string)question["code"]!["source"]!);
            if ((string)question["kind"]! == "codeOutput") { jobs.Add((id, code, new(Prints: (string)question["grading"]!["correct"]![0]!))); continue; }
            if (!evidence.TryGetValue(id, out var claim)) { problems.Add($"{id}: shows code without an entry in {Path.GetFileName(evidenceFile)}"); continue; }
            used.Add(id);
            if (claim.Fragment is not null) { fragments++; continue; }
            jobs.Add((id, claim.Before + code + claim.After, claim));
        }
        foreach (var question in pack["questions"]!.AsArray().Where(q => (string)q!["kind"]! == "crossCheck"))
            await foreach (var job in Combinations(question!)) jobs.Add(job);
        foreach (var id in evidence.Keys.Except(used)) problems.Add($"{id}: has evidence but no matching code");

        // Only authors who opt in need a running Docker daemon for the additional provider examples.
        if (Environment.GetEnvironmentVariable("LAB_VERIFY_MONGO") != "1")
            fragments += jobs.RemoveAll(job => job.Claim.Docker);

        var compiler = new LabCompiler(runner);
        using var scratch = new ScratchFolder();
        await Parallel.ForEachAsync(jobs.Select((job, index) => (job, index)), new ParallelOptions { MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount / 2) }, async (item, cancel) =>
        {
            var ((name, code, claim), index) = item;
            if (await Check(compiler, scratch, index, code, claim) is { } problem) problems.Add($"{name}: {problem}");
        });
        return (jobs.Count, jobs.Count(j => j.Claim.Error is not null), fragments, problems.Order().ToArray());
    }

    private async IAsyncEnumerable<(string Name, string Code, CodeEvidence Claim)> Combinations(JsonNode question)
    {
        var experiment = await File.ReadAllTextAsync(Path.Combine(kit.Root, "experiments", question["id"] + ".cs"));
        var check = question["crossCheck"]!;
        foreach (var outcome in check["outcomes"]!.AsArray())
        {
            var code = experiment;
            foreach (var part in check["parts"]!.AsArray())
            {
                var slot = (string)part!["slotId"]!;
                var choice = question["slots"]!.AsArray().Single(s => (string)s!["id"]! == slot)!["options"]!.AsArray().Single(o => (string)o!["id"]! == (string)outcome!["choice"]![slot]!)!;
                code = code.Replace($"/* slot:{slot} */", $"{part["before"]}\n{choice["text"]}\n{part["after"]}");
            }
            var prints = outcome!["results"]!.AsArray().Select(r => $"{r!["situationId"]}|{string.Join("|", check["columns"]!.AsArray().Select(c => $"{c}={r["cells"]![(string)c!]}"))}");
            yield return ($"{question["id"]} {string.Join("+", outcome["choice"]!.AsObject().Select(c => c.Value))}", code, new(Prints: string.Join("\n", prints)));
        }
    }

    private async Task<string?> Check(LabCompiler compiler, ScratchFolder scratch, int index, string code, CodeEvidence claim)
    {
        // A block with only types is a library; one with statements is a program.
        var tree = LabCompiler.Tree(new("example.cs", code));
        var root = (Microsoft.CodeAnalysis.CSharp.Syntax.CompilationUnitSyntax)tree.GetRoot();
        if (claim.Probe is { } probe)
        {
            var position = root.Usings.LastOrDefault()?.Span.End ?? 0;
            tree = LabCompiler.Tree(new("example.cs", code.Insert(position, $"\n{probe}\n")));
            root = (Microsoft.CodeAnalysis.CSharp.Syntax.CompilationUnitSyntax)tree.GetRoot();
        }
        var program = root.Members.OfType<Microsoft.CodeAnalysis.CSharp.Syntax.GlobalStatementSyntax>().Any();
        var built = compiler.Compile([tree], Path.Combine(scratch.Path, $"example{index}.dll"), program);
        if (claim.Error is { } error)
            return built.Errors.Any(e => e.Id == error) ? null : $"should not compile with {error}, but {(built.Assembly is null ? "gives " + built.Errors[0] : "compiles")}";
        if (built.Assembly is null) return $"does not compile: {string.Join(" | ", built.Errors.Take(3).Select(e => e.ToString()))}";
        if (claim.Prints is null) return "the evidence needs an expected output or compiler diagnostic";
        if (!program) return "provide an executable probe for this declaration";
        var run = await new IsolatedProcess(runner).Run(["main", built.Assembly], scratch.Sub($"room{index}"), TimeSpan.FromSeconds(claim.Docker ? 120 : 30));
        if (run.TimedOut) return "the example timed out";
        var printed = string.Join("\n", new[] { run.Output, run.ExitCode == 0 ? "" : run.Errors.Split("\n   at ")[0] }.Where(s => s.Length > 0));
        // Pact and Testcontainers also print native diagnostics with variable timings and container IDs.
        // Compare the probe line exactly, and never suppress a process failure.
        if (claim.Probe is not null && claim.Prints.StartsWith("probe: ", StringComparison.Ordinal) && run.ExitCode == 0)
            printed = string.Join("\n", Lines(printed).Where(l => l.StartsWith("probe: ", StringComparison.Ordinal)));
        if (run.ExitCode != 0 && printed.Length == 0) return $"the process exited with code {run.ExitCode}";
        return Same(printed, claim.Prints) ? null : $"prints\n{printed}\ninstead of\n{claim.Prints}";
    }

    private static bool Same(string a, string b) => Lines(a).SequenceEqual(Lines(b));
    private static IEnumerable<string> Lines(string text) => text.ReplaceLineEndings("\n").Trim().Split('\n').Select(l => l.TrimEnd());
    private static string Literal(string text) => text.Replace(@"\{{", "{{");

    private static bool LooksLikeCSharp(string text) =>
        text.StartsWith("// ") || text.Contains("\n}") || text.Contains(";\n") || text.EndsWith(';') && !text.StartsWith('<');
}
