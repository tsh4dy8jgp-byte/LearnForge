using System.Text.Json;
using Labs.Checks;
using Microsoft.CodeAnalysis;

namespace Labs.Engine;

/// <summary>Checks a folder with learner files. Both front ends call this, so they always show the same result.</summary>
public sealed class LabChecker(Kit kit)
{
    private readonly Lazy<RunnerLocation> runner = new(() => new RunnerLocation(kit));
    private readonly Lazy<LabCompiler> compiler = new(() => new LabCompiler(new RunnerLocation(kit)));
    private LabCompiler Compiler => compiler.Value;

    /// <param name="only">Runs just these steps, and all of them. Otherwise the check stops at the first step that is not done.</param>
    public async Task<LabResult> Check(Lab lab, string folder, int[]? only = null, CancellationToken cancel = default)
    {
        var steps = lab.Definition.Steps;
        var chosen = only ?? Enumerable.Range(1, steps.Length).ToArray();
        var results = new List<StepResult>();
        using var scratch = new ScratchFolder();
        var learner = Workspace.Files(folder).Where(f => f.EndsWith(".cs"))
            .Select(f => LabCompiler.Tree(new(f, File.ReadAllText(f)))).ToArray();

        var alone = Compiler.Compile(learner, Path.Combine(scratch.Path, "learner.dll"));
        if (alone.Errors.Length > 0)
        {
            results.AddRange(chosen.Select((n, i) => i == 0 ? Broken(n, steps[n - 1], alone.Errors) : new StepResult(n, steps[n - 1].Title, StepStatus.Waiting)));
            return new(lab.Name, lab.Definition.Title, results.ToArray());
        }

        // Steps run side by side to save time, but count in order: after the first one that is not done, the rest wait.
        using var abandon = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        using var slots = new SemaphoreSlim(Math.Clamp(Environment.ProcessorCount / 2, 1, 6));
        var running = chosen.Select(number => Task.Run(async () =>
        {
            await slots.WaitAsync(abandon.Token);
            try
            {
                var step = steps[number - 1];
                return step.Tests is { } tests ? await RunTests(lab, number, step, tests, learner, scratch, abandon.Token)
                    : await RunStep(lab, number, step, learner, folder, scratch, abandon.Token);
            }
            finally { slots.Release(); }
        }, abandon.Token)).ToArray();
        try
        {
            var stopped = false;
            foreach (var (number, task) in chosen.Zip(running))
            {
                if (stopped) { results.Add(new(number, steps[number - 1].Title, StepStatus.Waiting)); continue; }
                var result = await task;
                results.Add(result);
                stopped = only is null && result.Status is (StepStatus.Missed or StepStatus.Todo);
                if (stopped) await abandon.CancelAsync();
            }
        }
        finally
        {
            await abandon.CancelAsync();
            await Task.WhenAll(running).ContinueWith(_ => { }, TaskScheduler.Default);
        }
        cancel.ThrowIfCancellationRequested();
        return new(lab.Name, lab.Definition.Title, results.ToArray());
    }

    private static StepResult Broken(int number, LabStep step, CompileError[] errors) =>
        new(number, step.Title, StepStatus.Missed, "code that compiles", CompileHelp.For(errors[0].Id), $"{errors[0].File}, line {errors[0].Line}",
            errors.Take(3).Select(e => e.ToString()).ToArray());

    private async Task<StepResult> RunStep(Lab lab, int number, LabStep step, SyntaxTree[] learner, string folder, ScratchFolder scratch, CancellationToken cancel)
    {
        var check = LabCompiler.OnlyStep(LabCompiler.Tree(new("check.cs", await File.ReadAllTextAsync(lab.CheckFile, cancel))), number);
        var built = Compiler.Compile(learner.Append(check), Path.Combine(scratch.Path, $"step{number}.dll"));
        if (built.Assembly is null)
            return new(number, step.Title, StepStatus.Missed, "the types and members that the instruction names", "Your code compiles, but this step cannot use it yet: a name, type or parameter is different or missing.",
                step.File, built.Errors.Take(3).Select(e => $"{e.Id}: {e.Message}").ToArray());

        var room = scratch.Sub($"room{number}");
        foreach (var file in Workspace.Files(folder))
        {
            var copy = Path.Combine(room, Path.GetRelativePath(folder, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }
        var (report, run) = await Execute(["step", built.Assembly, $"Step{number}"], room, step, folder, scratch, cancel);
        return Result(number, step, report, run);
    }

    private async Task<StepResult> RunTests(Lab lab, int number, LabStep step, TestsCheck tests, SyntaxTree[] learner, ScratchFolder scratch, CancellationToken cancel)
    {
        var written = learner.Where(t => tests.Files.Contains(Path.GetFileName(t.FilePath))).ToArray();
        if (written.Length < tests.Files.Length)
            return new(number, step.Title, StepStatus.Todo, Look: tests.Files.First(f => !written.Any(t => Path.GetFileName(t.FilePath) == f)));
        var correct = Markers.Solution(await File.ReadAllTextAsync(Path.Combine(lab.SolutionFolder, tests.Subject), cancel));

        async Task<(StepReport? Report, RunOutcome Run)> Against(string subject, string name)
        {
            var built = Compiler.Compile(written.Append(LabCompiler.Tree(new(tests.Subject, subject))), Path.Combine(scratch.Path, $"tests{number}-{name}.dll"));
            if (built.Assembly is null)
                return (new(StepOutcome.Missed, "tests that use only the public members of " + tests.Subject, CompileHelp.For(built.Errors[0].Id) + " " + built.Errors[0], tests.Files[0]), new(0, false, "", ""));
            return await Execute(["tests", built.Assembly], scratch.Sub($"tests{number}-{name}"), step, scratch.Path, scratch, cancel);
        }

        var (report, run) = await Against(correct, "correct");
        if (report is not { Outcome: StepOutcome.Passed })
            return Result(number, step, report is { Outcome: StepOutcome.Missed } wrong ? wrong with { Expected = "your tests pass against the correct " + tests.Subject } : report, run);
        foreach (var (broken, index) in tests.Broken.Select((b, i) => (b, i + 1)))
        {
            if (!correct.Contains(broken.Find)) throw new LabException($"The lab itself is broken: {lab.Name} step {number} cannot find \"{broken.Find}\".");
            var (caught, execution) = await Against(correct.Replace(broken.Find, broken.Replace), $"broken{index}");
            // A crash, timeout or build error gives no evidence that a test detected the fault.
            if (caught is null || execution.TimedOut || execution.ExitCode != 0)
                return Result(number, step, null, execution);
            if (caught.Outcome == StepOutcome.Missed && caught.TestFailed) continue;
            if (caught.Outcome == StepOutcome.Passed)
                return new(number, step.Title, StepStatus.Missed, $"your tests fail against broken version {index} of {tests.Broken.Length}", "They all pass. " + broken.Clue, tests.Files[0]);
            return Result(number, step, caught, execution);
        }
        return new(number, step.Title, StepStatus.Passed);
    }

    private async Task<(StepReport? Report, RunOutcome Run)> Execute(string[] arguments, string room, LabStep step, string work, ScratchFolder scratch, CancellationToken cancel)
    {
        var answer = Path.Combine(scratch.Path, Path.GetFileName(room) + ".json");
        var run = await new IsolatedProcess(runner.Value).Run([.. arguments, answer], room, TimeSpan.FromSeconds(step.Seconds), new Dictionary<string, string> { ["LAB_WORK"] = work }, cancel);
        return (!run.TimedOut && File.Exists(answer) ? JsonSerializer.Deserialize<StepReport>(await File.ReadAllTextAsync(answer, cancel)) : null, run);
    }

    private static StepResult Result(int number, LabStep step, StepReport? report, RunOutcome run)
    {
        var output = run.Output.Length > 0 ? run.Output : null;
        if (run.TimedOut)
            return new(number, step.Title, StepStatus.Missed, $"an answer within {step.Seconds} seconds", "The step was stopped. Look for a loop that never ends, or a wait that nobody ends.", step.File, Output: output);
        if (report is null)
            return new(number, step.Title, StepStatus.Missed, "the program runs to the end",
                run.Errors.Contains("Stack overflow") ? "Stack overflow: a method or property calls itself without an end." : $"The process ended early with code {run.ExitCode}. {run.Errors.Split('\n')[0]}", step.File, Output: output);
        var status = report.Outcome switch
        {
            StepOutcome.Passed => StepStatus.Passed,
            StepOutcome.Skipped => StepStatus.Skipped,
            StepOutcome.Todo => StepStatus.Todo,
            _ => StepStatus.Missed,
        };
        return status == StepStatus.Passed ? new(number, step.Title, status)
            : new(number, step.Title, status, report.Expected, report.Actual, report.Look ?? step.File, Output: output);
    }
}
