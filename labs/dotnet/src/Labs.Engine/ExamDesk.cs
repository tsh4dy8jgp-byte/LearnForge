using System.Text.Json;

namespace Labs.Engine;

/// <summary>
/// Practical exams. The deadline is on the disk, so closing the terminal does not stop the clock. Only a check before the deadline counts.
/// </summary>
public sealed class ExamDesk(Kit kit, LabChecker checker, TimeProvider? clock = null)
{
    private readonly TimeProvider clock = clock ?? TimeProvider.System;
    private string Location => Path.Combine(kit.WorkFolder, "exam.json");

    public DateTimeOffset Now => clock.GetUtcNow();

    public ExamState? State => File.Exists(Location) ? JsonSerializer.Deserialize<ExamState>(File.ReadAllText(Location), Kit.Json) : null;

    /// <summary>The exam whose clock is running, or null.</summary>
    public ExamState? Running => State is { Finished: false } state && Now < state.Deadline ? state : null;

    /// <summary>Hints and solutions stay closed while the clock runs.</summary>
    public void RequireNoExam()
    {
        if (Running is { } exam) throw new LabException($"Hints and solutions are locked until the exam ends at {exam.Deadline.ToLocalTime():HH:mm}. To end it now, run: lab exam finish");
    }

    public string FolderOf(Exam exam, Lab task) => Path.Combine(kit.WorkFolder, "exams", exam.Name, task.Name);

    public ExamState Start(Exam exam)
    {
        if (State is { Finished: false } open) throw new LabException($"{open.Exam} is not finished. Run: lab exam finish");
        var folder = Path.Combine(kit.WorkFolder, "exams", exam.Name);
        if (Directory.Exists(folder)) Directory.Move(folder, $"{folder}.old-{Now.ToLocalTime():yyyyMMdd-HHmmss}");
        foreach (var task in exam.Tasks) new Workspace(kit).StartIn(task, FolderOf(exam, task));
        var state = new ExamState(exam.Name, Now, Now.AddMinutes(exam.Definition.Minutes), false, null, []);
        Write(state);
        return state;
    }

    /// <summary>Checks every step of every task. Too late, it changes nothing.</summary>
    public async Task<ExamState> Check(CancellationToken cancel = default)
    {
        var state = Running ?? throw new LabException(State is { Finished: false } ? "The time is over. Run: lab exam finish" : "No exam is running. Run: lab exam");
        var exam = kit.FindExam(state.Exam);
        var results = new List<LabResult>();
        foreach (var task in exam.Tasks)
            results.Add(await checker.Check(task, FolderOf(exam, task), Enumerable.Range(1, task.Definition.Steps.Length).ToArray(), cancel));
        // A check that started in time counts, because nobody can know how long it takes.
        state = state with { Checked = Now, Results = results.ToArray() };
        Write(state);
        return state;
    }

    /// <summary>Ends the exam and writes the report. Before the deadline the files are checked once more.</summary>
    public async Task<(ExamState State, string Report, string File)> Finish(CancellationToken cancel = default)
    {
        if (State is not { Finished: false } state) throw new LabException("No exam is running. Run: lab exam");
        if (Running is not null) state = await Check(cancel);
        Write(state = state with { Finished = true });
        var exam = kit.FindExam(state.Exam);
        var report = ExamReport.Write(exam, state);
        var file = Path.Combine(kit.WorkFolder, "exams", $"{exam.Name}-{state.Started.ToLocalTime():yyyyMMdd-HHmm}.md");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, report);
        return (state, report, file);
    }

    private void Write(ExamState state)
    {
        Directory.CreateDirectory(kit.WorkFolder);
        File.WriteAllText(Location + ".new", JsonSerializer.Serialize(state, Kit.Json));
        File.Move(Location + ".new", Location, overwrite: true);
    }
}
