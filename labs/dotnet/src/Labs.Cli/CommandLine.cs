using Labs.Engine;
using Labs.Page;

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
          lab why [NAME] "TEXT"   say in one sentence why a step works, and compare it with a model
          lab defend [STOP]       rehearse the "Defend it" prompts for a stop aloud (2-minute guide)
          lab defend STOP "TEXT" [--score 0-3]  save your notes and reveal Answer / Because / Trade-off
          lab solution NAME       print a model solution
          lab serve               the same labs on a page in your browser

          lab exam                     show the practical exams, or the one that is running
          lab exam NAME --start        start the clock
          lab exam check               check every task; only a check before the end counts
          lab exam finish              end the exam and write the report

          lab start NAME --again        keep your files as work/NAME.old and start fresh
          lab check NAME --skip-ahead   refreshers only: run just the final steps

        NAME can be left out once you have started a lab.

        For authors:
          lab verify [NAME ...]   solutions pass, starters fail, planted mistakes are explained
          lab verify-course       every code sample of the course still does what it says
        """;

    private readonly LabDesk desk = new(kit);

    public async Task<int> Run(string[] args, CancellationToken cancel = default)
    {
        try
        {
            var flags = args.Where(a => a.StartsWith("--")).ToArray();
            var names = args.Where(a => !a.StartsWith("--")).Skip(1).ToArray();
            var command = args.FirstOrDefault(a => !a.StartsWith("--")) ?? "help";
            string[] allowed = command switch { "start" => ["--again"], "check" => ["--skip-ahead"], "exam" => ["--start"], "defend" => ["--score"], _ => [] };
            if (flags.Except([.. allowed, "--help"]).FirstOrDefault() is { } unknown) throw new LabException($"lab {command} does not know {unknown}. Run: lab help");
            if (flags.Contains("--help")) command = "help";
            // Remove flag values (like "2" after "--score") from positional names if present.
            if (command == "defend") names = [];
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
                case "why": return Why(names);
                case "defend": return Defend(args);
                case "serve": return await Serve(names, cancel);
                case "exam": return await RunExam(names, flags.Contains("--start"), cancel);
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
        names.Length > 0 ? Named(names) : desk.Current is { } current ? kit.Find(current) : throw new LabException("Start a lab first. Run: lab list");

    private int List()
    {
        var all = kit.All();
        var width = all.Max(l => l.Name.Length);
        foreach (var lab in all)
        {
            var done = desk.Progress(lab);
            var state = done.Done ? "done" : desk.Started(lab) ? $"{done.Passed.Length}/{lab.Definition.Steps.Length}" : "";
            output.WriteLine($"{state,5}  {lab.Name.PadRight(width)}  {lab.Definition.Title}{(lab.Definition.Refresher ? " (refresher)" : "")}, {lab.Definition.Minutes} min");
        }
        return 0;
    }

    private int Start(Lab lab, bool again)
    {
        var written = desk.Start(lab, again);
        output.WriteLine(written.Count > 0 ? $"work/{lab.Name}: {string.Join(", ", written)}" : $"work/{lab.Name} was already started. Nothing was changed.");
        if (again) output.WriteLine($"Your earlier files are kept next to it, in a folder that starts with {lab.Name}.old.");
        output.WriteLine();
        return Next(lab);
    }

    private int Next(Lab lab)
    {
        desk.RequireStarted(lab);
        if (desk.NextStep(lab) is not { } number) { output.WriteLine($"{lab.Definition.Title}: every step is done."); return 0; }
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
        var result = await desk.Check(lab, skipAhead, cancel);
        Print(result);
        if (result.Done) output.WriteLine(skipAhead ? "The final steps pass, so this refresher is done." : "Lab done.");
        else if (result.Current is not null) output.WriteLine("lab next shows the instruction, lab hint gives a hint.");
        if (!skipAhead && desk.Reasons(lab).FirstOrDefault(r => r.Answer is null) is { } open) Ask(open);
        return result.Failed ? 1 : 0;
    }

    private void Ask(ReasonState open)
    {
        output.WriteLine($"\nStep {open.Step} passes. {open.Question}");
        output.WriteLine("Answer in one sentence: lab why \"...\"");
    }

    private int Why(string[] words)
    {
        var named = words.Length > 0 && kit.All().Any(l => l.Name == words[0]);
        var lab = Current(named ? words[..1] : []);
        var text = string.Join(' ', named ? words[1..] : words);
        if (text.Length > 0)
        {
            var answer = desk.Explain(lab, text);
            output.WriteLine($"{answer.Question}\n\n  You:    {answer.Answer}\n  Model:  {answer.Model}\n\nCompare them yourself. Your sentence is saved in work/progress.json and is not graded.");
            return 0;
        }
        desk.RequireStarted(lab);
        var all = desk.Reasons(lab);
        foreach (var given in all.Where(r => r.Answer is not null)) output.WriteLine($"{given.Question}\n  You:    {given.Answer}\n  Model:  {given.Model}\n");
        if (all.FirstOrDefault(r => r.Answer is null) is { } open) Ask(open); else output.WriteLine("There is no open question.");
        return 0;
    }

    private int Defend(string[] rawArgs)
    {
        int? score = null;
        var rest = new List<string>();
        var skippedCommand = false;
        for (var i = 0; i < rawArgs.Length; i++)
        {
            if (rawArgs[i] == "--score")
            {
                if (i + 1 >= rawArgs.Length || !int.TryParse(rawArgs[++i], out var parsed) || parsed is < 0 or > 3)
                    throw new LabException("Use --score followed by 0, 1, 2 or 3.");
                score = parsed;
                continue;
            }
            if (!skippedCommand && rawArgs[i] == "defend") { skippedCommand = true; continue; }
            rest.Add(rawArgs[i]);
        }
        var stop = rest.Count > 0 ? rest[0] : (desk.Current is { } current ? kit.Find(current).Definition.Stop : null);
        if (stop is null) throw new LabException("Name a stop or start a lab first. Run: lab defend resilience");
        var text = rest.Count > 1 ? string.Join(' ', rest.Skip(1)) : "";
        if (text.Length > 0)
        {
            var saved = desk.SaveDefense(stop, text, score);
            output.WriteLine($"{saved.Prompt}\n\n  You:    {saved.Answer}" + (saved.Score is { } s ? $" (self-score {s}/3)" : "") + $"\n  Model:\n  {saved.Model.Replace("\n", "\n  ")}\n\nSaved in work/progress.json. It stays on this computer and is not graded.");
            return 0;
        }
        var cards = desk.DefendCards(stop);
        if (cards.Count == 0) throw new LabException($"No defend-it cards found for \"{stop}\".");
        output.WriteLine($"Defend aloud ({cards[0].Stop}) · Take 2 minutes: Answer, Because, Trade-off.\n");
        foreach (var card in cards.Where(c => c.Answer is not null))
            output.WriteLine($"  [saved{(card.Score is { } s ? $" {s}/3" : "")}] {card.Prompt}\n    You: {card.Answer}\n    {card.Model.Replace("\n", "\n    ")}\n");
        if (cards.FirstOrDefault(c => c.Answer is null) is { } open)
        {
            output.WriteLine($"Next prompt:\n  {open.Prompt}\n");
            output.WriteLine($"Save notes and compare: lab defend {stop} \"...\" [--score 0-3]");
        }
        else output.WriteLine("Every defend-it card for this stop has saved notes.");
        return 0;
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
        desk.RequireStarted(lab);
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
        output.WriteLine(desk.Hint(lab) is { } hint ? $"Step {hint.Step}, hint {hint.Number} of {hint.Total}: {hint.Hint}" : "Every step is done.");
        return 0;
    }

    private int Solution(Lab lab)
    {
        foreach (var (file, text) in desk.Solution(lab))
        {
            output.WriteLine($"// ----- {file} -----");
            output.WriteLine(text);
        }
        return 0;
    }

    private async Task<int> Serve(string[] names, CancellationToken cancel)
    {
        if (names is not ([] or [_]) || !int.TryParse(names.FirstOrDefault("0"), out var port) || port is < 0 or > 65535) throw new LabException("lab serve takes at most a port number, such as: lab serve 5090");
        try
        {
            await using var page = await PageServer.Start(kit, port);
            output.WriteLine("Open this address in a browser on this computer. Ctrl+C stops the page.");
            output.WriteLine();
            output.WriteLine("  " + page.Link);
            try { await Task.Delay(Timeout.Infinite, cancel); }
            catch (OperationCanceledException) { }
            return 0;
        }
        catch (IOException) { throw new LabException($"Port {port} is in use. Run lab serve without a number."); }
    }

    private async Task<int> RunExam(string[] names, bool start, CancellationToken cancel)
    {
        var exams = desk.Exams;
        switch (names)
        {
            case []:
                if (exams.State is { Finished: false } open) return Clock(open);
                foreach (var exam in kit.Exams()) output.WriteLine($"  {exam.Name}  {exam.Definition.Title}, {exam.Definition.Minutes} min, {exam.Tasks.Count} tasks");
                output.WriteLine("\nThe tasks are in this repository. Do not open the folder exams before you start.\nStart the clock with: lab exam NAME --start");
                return 0;
            case ["check"]:
                var state = await exams.Check(cancel);
                foreach (var result in state.Results) { output.WriteLine(result.Title); Print(result); }
                return Clock(state);
            case ["finish"]:
                var (_, report, file) = await exams.Finish(cancel);
                output.WriteLine(report);
                output.WriteLine($"Saved as {file}");
                return 0;
            case [var name]:
                var chosen = kit.FindExam(name);
                if (!start)
                {
                    output.WriteLine($"{chosen.Definition.Title}: {chosen.Tasks.Count} tasks in {chosen.Definition.Minutes} minutes. Hints and solutions are locked.\nStart the clock with: lab exam {name} --start");
                    return 0;
                }
                var started = exams.Start(chosen);
                foreach (var task in chosen.Tasks)
                {
                    output.WriteLine($"\n{task.Definition.Title}\n{exams.FolderOf(chosen, task)}");
                    foreach (var (step, i) in task.Definition.Steps.Select((s, i) => (s, i + 1))) output.WriteLine($"  {i}. {step.Title}. {step.Instruction}");
                }
                output.WriteLine();
                return Clock(started);
            default: throw new LabException("Name one exam. Run: lab exam");
        }
    }

    private int Clock(ExamState state)
    {
        var left = state.Deadline - desk.Exams.Now;
        output.WriteLine(left > TimeSpan.Zero
            ? $"{Math.Ceiling(left.TotalMinutes)} minutes left, until {state.Deadline.ToLocalTime():HH:mm}. Run lab exam check as often as you like, and lab exam finish at the end."
            : "The time is over. The last check in time counts. Run: lab exam finish");
        return 0;
    }

    private async Task<int> Verify(string[] names, CancellationToken cancel)
    {
        var exams = kit.Exams();
        var labs = names.Length > 0 ? names.SelectMany(n => exams.FirstOrDefault(e => e.Name == n)?.Tasks ?? [kit.Find(n)]).ToArray() : [.. kit.All(), .. exams.SelectMany(e => e.Tasks)];
        var verifier = new LabVerifier(desk.Checker);
        var failed = 0;
        var incomplete = 0;
        foreach (var lab in labs)
        {
            var (problems, skipped) = await verifier.Verify(lab, cancel, exam: lab.Folder.StartsWith(kit.ExamsFolder));
            output.WriteLine($"{(problems.Count > 0 ? "FAIL" : skipped.Count > 0 ? "skip" : "ok  ")} {lab.Name}: {lab.Definition.Steps.Length} steps, {lab.Definition.Mistakes.Length} planted mistakes" + (skipped.Count > 0 ? $", {skipped.Count} steps skipped" : ""));
            foreach (var reason in skipped) output.WriteLine($"     skip {reason}");
            foreach (var problem in problems) output.WriteLine($"     {problem}");
            if (problems.Count > 0) failed++;
            else if (skipped.Count > 0) incomplete++;
        }
        output.WriteLine($"{labs.Length - failed - incomplete} of {labs.Length} labs verified, {incomplete} incomplete");
        return failed == 0 ? 0 : 1;
    }

    private async Task<int> VerifyCourse()
    {
        var pack = Path.GetFullPath(Path.Combine(kit.Root, "..", "..", "packs", "dotnet-test-automation.json"));
        var (count, diagnostics, fragments, problems) = await new CourseVerifier(kit).Verify(pack, Path.Combine(kit.Root, "course-evidence.json"));
        foreach (var problem in problems) output.WriteLine(problem + "\n");
        output.WriteLine($"{count} checks ({diagnostics} expected compiler errors), {problems.Count} problems, {fragments} skipped" + (fragments > 0 ? " (set LAB_VERIFY_MONGO=1 for Docker examples)" : ""));
        return problems.Count == 0 ? 0 : 1;
    }
}
