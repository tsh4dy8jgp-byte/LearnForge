namespace Labs.Engine;

/// <summary>For authors: solutions pass, starters fail, and every planted mistake produces its message.</summary>
public sealed class LabVerifier(LabChecker checker)
{
    public async Task<(IReadOnlyList<string> Problems, IReadOnlyList<string> Skipped)> Verify(Lab lab, CancellationToken cancel = default, bool exam = false)
    {
        var problems = Structure(lab, exam).ToList();
        using var scratch = new ScratchFolder();

        var solution = scratch.Sub("solution");
        Workspace.WriteSolution(lab, solution);
        var solved = await checker.Check(lab, solution, Numbers(lab), cancel);
        problems.AddRange(solved.Steps.Where(s => s.Status is not (StepStatus.Passed or StepStatus.Skipped)).Select(s => $"the solution does not pass step {s.Number}: {Describe(s)}"));
        var skipped = new Dictionary<int, string>();
        void RecordSkip(StepResult step, string phase)
        {
            if (step.Status == StepStatus.Skipped)
                skipped.TryAdd(step.Number, $"step {step.Number} ({phase}): {step.Actual}");
        }
        foreach (var step in solved.Steps) RecordSkip(step, "solution");

        var starter = scratch.Sub("starter");
        Workspace.WriteStarter(lab, starter);
        var untouched = await checker.Check(lab, starter, Numbers(lab), cancel);
        foreach (var step in untouched.Steps) RecordSkip(step, "starter");
        // The first step must fail, or "next" would have nothing to ask for. Later ones may not pass by accident either.
        problems.AddRange(untouched.Steps.Where(s => s.Status == StepStatus.Passed).Select(s => $"the starter already passes step {s.Number}"));
        problems.AddRange(untouched.Steps.Where(s => s.Compiler is { Length: > 0 } && s.Expected == "code that compiles").Take(1).Select(s => $"the starter does not compile: {s.Compiler![0]}"));

        foreach (var (mistake, index) in lab.Definition.Mistakes.Select((m, i) => (m, i + 1)))
        {
            var folder = scratch.Sub($"mistake{index}");
            Workspace.WriteSolution(lab, folder);
            var file = Path.Combine(folder, mistake.File);
            var text = File.ReadAllText(file);
            if (text.Split(mistake.Find).Length != 2) { problems.Add($"mistake {index}: \"{mistake.Find}\" must occur exactly once in {mistake.File}"); continue; }
            File.WriteAllText(file, text.Replace(mistake.Find, mistake.Replace));
            var step = (await checker.Check(lab, folder, [mistake.Step], cancel)).Steps[0];
            if (step.Status == StepStatus.Skipped)
            {
                RecordSkip(step, $"mistake {index}");
                continue;
            }
            if (step.Status == StepStatus.Passed) problems.Add($"mistake {index}: step {mistake.Step} passes although {mistake.File} says \"{mistake.Replace}\"");
            else if (!Describe(step).Contains(mistake.Says)) problems.Add($"mistake {index}: step {mistake.Step} should say \"{mistake.Says}\" but says: {Describe(step)}");
        }
        return (problems, skipped.Values.ToArray());
    }

    private static int[] Numbers(Lab lab) => Enumerable.Range(1, lab.Definition.Steps.Length).ToArray();

    private static string Describe(StepResult step) => $"expected {step.Expected}; actual {step.Actual}; look {step.Look}" + (step.Compiler is { } compiler ? "; " + string.Join(" | ", compiler) : "");

    private static IEnumerable<string> Structure(Lab lab, bool exam)
    {
        var steps = lab.Definition.Steps;
        var small = steps.Count(s => s is { Challenge: false, Memory: false });
        if (exam)
        {
            if (small is < 3 or > 6 || steps.Any(s => s.Challenge)) yield return $"an exam task has 3 to 6 steps and no challenge, this one has {small}";
            if (steps.Any(s => s.Hints.Length > 0)) yield return "an exam task has no hints";
        }
        else if (lab.Definition.Refresher)
        {
            if (small is < 6 or > 10) yield return $"a refresher has 6 to 10 steps, this one has {small}";
            if (steps.Any(s => s.Challenge)) yield return "a refresher has no challenge";
            if (!steps.Any(s => s.Final)) yield return "a refresher marks its final steps for --skip-ahead";
        }
        else
        {
            if (small is < 5 or > 10) yield return $"a lab has 5 to 10 small steps, this one has {small}";
            // A step from memory may follow the challenge.
            if (steps.Count(s => s.Challenge) != 1 || !steps[^(steps[^1].Memory ? 2 : 1)].Challenge) yield return "a lab ends with exactly one challenge, or with a challenge and a step from memory";
            if (steps.Count(s => s.Reason is not null) < 2) yield return "a lab asks for a reason after at least two steps";
        }
        foreach (var (step, number) in steps.Select((s, i) => (s, i + 1)))
        {
            if (!exam && step.Hints.Length < 2) yield return $"step {number} needs at least two hints";
            if (step.Memory && File.Exists(Path.Combine(lab.SolutionFolder, step.File)) && Markers.Starter(File.ReadAllText(Path.Combine(lab.SolutionFolder, step.File)), step.File).Split('\n').Any(l => l.Trim() is { Length: > 0 } t && !t.StartsWith("//")))
                yield return $"step {number} is from memory, so {step.File} must start with comments only";
            if (!File.Exists(Path.Combine(lab.SolutionFolder, step.File))) yield return $"step {number} names {step.File}, which does not exist";
        }
        if (lab.Definition.Mistakes.Length < 2) yield return "plant at least two mistakes";
    }
}
