using System.Text.Json;

namespace Labs.Engine;

/// <summary>What the learner has done, in work/progress.json. It stays on this computer and never reaches LearnForge.</summary>
public sealed class ProgressFile(Kit kit)
{
    private sealed record Contents(
        string? Current,
        Dictionary<string, LabProgress> Labs,
        Dictionary<string, string>? Defenses = null,
        Dictionary<string, int>? DefenseScores = null);

    private string Location => Path.Combine(kit.WorkFolder, "progress.json");

    public string? Current => Read().Current;
    public LabProgress Of(string lab) => Read().Labs.GetValueOrDefault(lab) ?? LabProgress.None;

    public void Begin(string lab, bool again)
    {
        var all = Read();
        // The sentences are the learner's own words, so they outlive a fresh start.
        if (again) all.Labs[lab] = LabProgress.None with { Reasons = all.Labs.GetValueOrDefault(lab)?.Reasons };
        Write(all with { Current = lab });
    }

    public void Record(Lab lab, LabResult result, bool skippedAhead = false)
    {
        var all = Read();
        var before = all.Labs.GetValueOrDefault(lab.Name) ?? LabProgress.None;
        var passed = result.Steps.Where(s => s.Status == StepStatus.Passed).Select(s => s.Number).ToArray();
        // A lab that was done stays done, also while the learner experiments with it.
        all.Labs[lab.Name] = before with { Passed = skippedAhead ? before.Passed.Union(passed).Order().ToArray() : passed, Done = before.Done || result.Done };
        Write(all with { Current = lab.Name });
    }

    /// <summary>Gives the next hint of a step and remembers how many were used.</summary>
    public (string Hint, int Number, int Total) NextHint(Lab lab, int step)
    {
        var all = Read();
        var before = all.Labs.GetValueOrDefault(lab.Name) ?? LabProgress.None;
        var hints = lab.Definition.Steps[step - 1].Hints;
        var number = Math.Min(before.Hints.GetValueOrDefault(step) + 1, hints.Length);
        var used = new Dictionary<int, int>(before.Hints) { [step] = number };
        all.Labs[lab.Name] = before with { Hints = used };
        Write(all);
        return (hints[number - 1], number, hints.Length);
    }

    public void SaveReason(string lab, int step, string text)
    {
        var all = Read();
        var before = all.Labs.GetValueOrDefault(lab) ?? LabProgress.None;
        all.Labs[lab] = before with { Reasons = new(before.Reasons ?? []) { [step] = text } };
        Write(all);
    }

    public IReadOnlyDictionary<string, string> Defenses => Read().Defenses ?? [];
    public IReadOnlyDictionary<string, int> DefenseScores => Read().DefenseScores ?? [];

    public void SaveDefense(string cardId, string text, int? score)
    {
        var all = Read();
        var defenses = new Dictionary<string, string>(all.Defenses ?? []) { [cardId] = text };
        var scores = new Dictionary<string, int>(all.DefenseScores ?? []);
        if (score is { } value) scores[cardId] = value;
        Write(all with { Defenses = defenses, DefenseScores = scores.Count > 0 ? scores : null });
    }

    /// <summary>The first step that the last check did not pass.</summary>
    public int? NextStep(Lab lab)
    {
        var passed = Of(lab.Name).Passed;
        return Enumerable.Range(1, lab.Definition.Steps.Length).Where(n => !passed.Contains(n)).Cast<int?>().FirstOrDefault();
    }

    private Contents Read()
    {
        try
        {
            if (File.Exists(Location)) return JsonSerializer.Deserialize<Contents>(File.ReadAllText(Location), Kit.Json) ?? new(null, []);
        }
        catch (JsonException) { File.Move(Location, Location + ".damaged", overwrite: true); }
        return new(null, []);
    }

    private void Write(Contents contents)
    {
        Directory.CreateDirectory(kit.WorkFolder);
        var temporary = Location + ".new";
        File.WriteAllText(temporary, JsonSerializer.Serialize(contents, Kit.Json));
        File.Move(temporary, Location, overwrite: true);
    }
}
