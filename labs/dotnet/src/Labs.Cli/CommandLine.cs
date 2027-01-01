using Labs.Engine;

namespace Labs.Cli;

/// <summary>The commands. They only print; every decision about a lab is made by the engine.</summary>
public sealed class CommandLine(Kit kit, TextWriter output)
{
    private const string Help = """
        Labs of the .NET test automation course. Your code runs on this computer and nowhere else.

          lab list                show every lab and what you have done
          lab start NAME          copy the starter files to work/NAME
          lab next                show the current step and its instruction
          lab check [NAME]        test your files, step by step
          lab watch [NAME]        check again every time you save
          lab hint [NAME]         one more hint for the current step
          lab solution NAME       print a model solution

          lab start NAME --again        keep your files as work/NAME.old and start fresh
          lab check NAME --skip-ahead   refreshers only: run just the final steps

        NAME can be left out once you have started a lab.

        For authors:
          lab verify [NAME ...]   solutions pass, starters fail, planted mistakes are explained
          lab verify-course       every code sample of the course still does what it says
        """;

    private readonly LabChecker checker = new(kit);
    private readonly ProgressFile progress = new(kit);
    private readonly Workspace workspace = new(kit);

    public async Task<int> Run(string[] args, CancellationToken cancel = default)
    {
        try
        {
            var flags = args.Where(a => a.StartsWith("--")).ToArray();
            var names = args.Where(a => !a.StartsWith("--")).Skip(1).ToArray();
            var command = args.FirstOrDefault(a => !a.StartsWith("--")) ?? "help";
            string[] allowed = command switch { "start" => ["--again"], "check" => ["--skip-ahead"], _ => [] };
            if (flags.Except([.. allowed, "--help"]).FirstOrDefault() is { } unknown) throw new LabException($"lab {command} does not know {unknown}. Run: lab help");
            if (flags.Contains("--help")) command = "help";
            switch (command)
            {
                case "help": output.WriteLine(Help); return 0;
                case "setup": output.WriteLine("The lab kit is ready. Run: lab list"); return 0;
                case "list": return List();
                case "start": return Start(Named(names), flags.Contains("--again"));
                case "next": return Next(Current(names));
                case "check": return await Check(Current(names), flags.Contains("--skip-ahead"), cancel);
                case "watch": return await Watch(Current(names), cancel);
                case "hint": return Hint(Current(names));
                case "solution": return Solution(Named(names));
                case "verify": return await Verify(names, cancel);
                case "verify-course": return await VerifyCourse();
                default: throw new LabException($"There is no command \"{command}\". Run: lab help");
            }
        }
        catch (LabException error) { output.WriteLine(error.Message); return 2; }
        catch (OperationCanceledException) { return 130; }
    }

    private Lab Named(string[] names) => names is [var name] ? kit.Find(name) : throw new LabException("Name one lab. Run: lab list");

    private Lab Current(string[] names) =>
        names.Length > 0 ? Named(names) : progress.Current is { } current ? kit.Find(current) : throw new LabException("Start a lab first. Run: lab list");

    private int List()
    {
        var all = kit.All();
        var width = all.Max(l => l.Name.Length);
        foreach (var lab in all)
        {
            var done = progress.Of(lab.Name);
            var state = done.Done ? "done" : workspace.Started(lab) ? $"{done.Passed.Length}/{lab.Definition.Steps.Length}" : "";
            output.WriteLine($"{state,5}  {lab.Name.PadRight(width)}  {lab.Definition.Title}{(lab.Definition.Refresher ? " (refresher)" : "")}, {lab.Definition.Minutes} min");
        }
        return 0;
    }

    private int Start(Lab lab, bool again)
    {
        var written = workspace.Start(lab, again);
        progress.Begin(lab.Name, again);
        output.WriteLine(written.Count > 0 ? $"work/{lab.Name}: {string.Join(", ", written)}" : $"work/{lab.Name} was already started. Nothing was changed.");
        if (again) output.WriteLine($"Your earlier files are kept next to it, in a folder that starts with {lab.Name}.old.");
        output.WriteLine();
        return Next(lab);
    }

    private int Next(Lab lab)
    {
        RequireStarted(lab);
        if (progress.NextStep(lab) is not { } number) { output.WriteLine($"{lab.Definition.Title}: every step is done."); return 0; }
        var step = lab.Definition.Steps[number - 1];
        output.WriteLine($"{lab.Definition.Title}, {(step.Challenge ? "challenge" : $"step {number} of {lab.Definition.Steps.Length}")}: {step.Title}");
        output.WriteLine();
        output.WriteLine(step.Instruction);
        output.WriteLine();
        output.WriteLine($"Edit {Path.Combine(kit.WorkOf(lab), step.File)}");
        output.WriteLine("Then run: lab check");
        return 0;
    }

    private async Task<int> Check(Lab lab, bool skipAhead, CancellationToken cancel)
    {
        RequireStarted(lab);
        int[]? only = null;
        if (skipAhead)
        {
            if (!lab.Definition.Refresher) throw new LabException("Only refreshers can be skipped ahead.");
            only = lab.Definition.Steps.Select((s, i) => (s, i)).Where(p => p.s.Final).Select(p => p.i + 1).ToArray();
        }
        var result = await checker.Check(lab, kit.WorkOf(lab), only, cancel);
        progress.Record(lab, result, skipAhead);
        Print(result);
        if (result.Done) output.WriteLine(skipAhead ? "The final steps pass, so this refresher is done." : "Lab done.");
        else if (result.Current is not null) output.WriteLine("lab next shows the instruction, lab hint gives a hint.");
        return result.Failed ? 1 : 0;
    }

    private void Print(LabResult result)
    {
        foreach (var step in result.Steps)
        {
            var mark = step.Status switch { StepStatus.Passed => "ok  ", StepStatus.Missed => "miss", StepStatus.Todo => "TODO", StepStatus.Skipped => "skip", _ => "wait" };
            output.WriteLine($"  {mark} {step.Number}. {step.Title}");
            if (step.Status is StepStatus.Passed or StepStatus.Waiting) continue;
            if (step.Status == StepStatus.Skipped) { Detail("Reason", step.Actual); continue; }
            if (step.Status == StepStatus.Todo && step.Expected is null) Detail("Actual", step.Actual ?? "This step is still a TODO.");
            else { Detail("Expected", step.Expected); Detail("Actual", step.Actual); }
            Detail("Look at", step.Look);
            foreach (var line in step.Compiler ?? []) output.WriteLine("       " + line);
            if (step.Output is not null) Detail("Printed", step.Output);
        }
        output.WriteLine($"  {result.Passed} of {result.Steps.Length} steps done" + (result.Skipped > 0 ? $", {result.Skipped} skipped and not counted as done" : ""));
    }

    private void Detail(string name, string? text)
    {
        if (text is not null) output.WriteLine($"       {name + ":",-9} {text.Replace("\n", "\n                 ")}");
    }

    private async Task<int> Watch(Lab lab, CancellationToken cancel)
    {
        RequireStarted(lab);
        output.WriteLine($"Watching work/{lab.Name}. Save a file to check it. Ctrl+C stops.");
        string? seen = null;
        while (!cancel.IsCancellationRequested)
        {
            if (Workspace.Fingerprint(kit.WorkOf(lab)) is { } now && now != seen)
            {
                seen = now;
                output.WriteLine($"\n{DateTime.Now:HH:mm:ss}");
                if (await Check(lab, skipAhead: false, cancel) == 0) return 0;
            }
            await Task.Delay(300, cancel);
        }
        return 130;
    }

    private int Hint(Lab lab)
    {
        RequireStarted(lab);
        if (progress.NextStep(lab) is not { } step) { output.WriteLine("Every step is done."); return 0; }
        var (hint, number, total) = progress.NextHint(lab, step);
        output.WriteLine($"Step {step}, hint {number} of {total}: {hint}");
        return 0;
    }

    private int Solution(Lab lab)
    {
        foreach (var file in Directory.EnumerateFiles(lab.SolutionFolder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            output.WriteLine($"// ----- {Path.GetRelativePath(lab.SolutionFolder, file).Replace('\\', '/')} -----");
            output.WriteLine(Markers.Solution(File.ReadAllText(file)));
        }
        return 0;
    }

    private async Task<int> Verify(string[] names, CancellationToken cancel)
    {
        var labs = names.Length > 0 ? names.Select(kit.Find).ToArray() : kit.All();
        var verifier = new LabVerifier(checker);
        var failed = 0;
        foreach (var lab in labs)
        {
            var (problems, skipped) = await verifier.Verify(lab, cancel);
            output.WriteLine($"{(problems.Count == 0 ? "ok  " : "FAIL")} {lab.Name}: {lab.Definition.Steps.Length} steps, {lab.Definition.Mistakes.Length} planted mistakes" + (skipped.Count > 0 ? $", {skipped.Count} steps skipped" : ""));
            foreach (var reason in skipped) output.WriteLine($"     skip {reason}");
            foreach (var problem in problems) output.WriteLine($"     {problem}");
            failed += problems.Count > 0 ? 1 : 0;
        }
        output.WriteLine($"{labs.Count - failed} of {labs.Count} labs verified");
        return failed == 0 ? 0 : 1;
    }

    private async Task<int> VerifyCourse()
    {
        var pack = Path.GetFullPath(Path.Combine(kit.Root, "..", "..", "packs", "dotnet-test-automation.json"));
        var (count, fragments, problems) = await new CourseVerifier(kit).Verify(pack, Path.Combine(kit.Root, "course-evidence.json"));
        foreach (var problem in problems) output.WriteLine(problem + "\n");
        output.WriteLine($"{count} samples and keys run, {problems.Count} problems, {fragments} fragments not run");
        return problems.Count == 0 ? 0 : 1;
    }

    private void RequireStarted(Lab lab)
    {
        if (!workspace.Started(lab)) throw new LabException($"Start it first. Run: lab start {lab.Name}");
    }
}
