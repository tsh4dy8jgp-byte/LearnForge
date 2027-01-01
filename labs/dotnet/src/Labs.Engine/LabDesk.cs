namespace Labs.Engine;

/// <summary>What a learner can do with a lab. The command line and the browser page both use this, so they cannot differ.</summary>
public sealed class LabDesk(Kit kit)
{
    public const int MaxReason = 500;

    private readonly ProgressFile progress = new(kit);
    private readonly Workspace workspace = new(kit);

    public Kit Kit { get; } = kit;
    public LabChecker Checker { get; } = new(kit);
    public ExamDesk Exams { get; } = new(kit, new LabChecker(kit));

    public string? Current => progress.Current;
    public bool Started(Lab lab) => workspace.Started(lab);
    public LabProgress Progress(Lab lab) => progress.Of(lab.Name);
    public int? NextStep(Lab lab) => progress.NextStep(lab);

    public IReadOnlyList<string> Start(Lab lab, bool again = false)
    {
        var written = workspace.Start(lab, again);
        progress.Begin(lab.Name, again);
        return written;
    }

    public async Task<LabResult> Check(Lab lab, bool skipAhead = false, CancellationToken cancel = default)
    {
        RequireStarted(lab);
        int[]? only = null;
        if (skipAhead)
        {
            if (!lab.Definition.Refresher) throw new LabException("Only refreshers can be skipped ahead.");
            only = lab.Definition.Steps.Select((s, i) => (s, i)).Where(p => p.s.Final).Select(p => p.i + 1).ToArray();
        }
        var result = await Checker.Check(lab, Kit.WorkOf(lab), only, cancel);
        progress.Record(lab, result, skipAhead);
        return result;
    }

    public (int Step, string Hint, int Number, int Total)? Hint(Lab lab)
    {
        RequireStarted(lab);
        Exams.RequireNoExam();
        if (progress.NextStep(lab) is not { } step) return null;
        var (hint, number, total) = progress.NextHint(lab, step);
        return (step, hint, number, total);
    }

    /// <summary>The questions of all steps that pass, with the learner's sentences. A model sentence appears only next to a sentence.</summary>
    public IReadOnlyList<ReasonState> Reasons(Lab lab)
    {
        var done = progress.Of(lab.Name);
        return [.. lab.Definition.Steps.Select((step, i) => (step.Reason, Number: i + 1))
            .Where(s => s.Reason is not null && (done.Passed.Contains(s.Number) || done.Reasons?.ContainsKey(s.Number) == true))
            .Select(s => done.Reasons?.GetValueOrDefault(s.Number) is { } answer
                ? new ReasonState(s.Number, s.Reason!.Question, answer, s.Reason.Model)
                : new ReasonState(s.Number, s.Reason!.Question, null, null))];
    }

    /// <summary>Saves the sentence and returns it with the model. Without a step number it answers the first open question.</summary>
    public ReasonState Explain(Lab lab, string text, int? step = null)
    {
        RequireStarted(lab);
        Exams.RequireNoExam();
        text = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (text.Length is 0 or > MaxReason) throw new LabException($"Write one sentence, with at most {MaxReason} characters.");
        var all = Reasons(lab);
        var question = (step is null ? all.FirstOrDefault(r => r.Answer is null) : all.FirstOrDefault(r => r.Step == step))
            ?? throw new LabException("There is no open question. One comes after some of the steps that pass.");
        progress.SaveReason(lab.Name, question.Step, text);
        return Reasons(lab).Single(r => r.Step == question.Step);
    }

    public IEnumerable<(string File, string Text)> Solution(Lab lab)
    {
        Exams.RequireNoExam();
        return Directory.EnumerateFiles(lab.SolutionFolder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            .Select(file => (Path.GetRelativePath(lab.SolutionFolder, file).Replace('\\', '/'), Markers.Solution(File.ReadAllText(file))));
    }

    public void RequireStarted(Lab lab)
    {
        if (!workspace.Started(lab)) throw new LabException($"Start it first. Run: lab start {lab.Name}");
    }
}
