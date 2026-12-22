namespace LearnForge.Core;

public static partial class ContentEngine
{
    private static void ValidateNetwork(Pack pack, CourseNetwork network, Action<string, string> error)
    {
        if (network.Lines.Length is < 2 or > 12) error("network", "A network has 2–12 lines.");
        if (network.Lines.Length > 0 && network.Lines.All(l => l.Planned)) error("network", "At least one line must be available.");
        var lineIds = new HashSet<string>();
        var codes = new HashSet<string>();
        var objectives = pack.Objectives.DistinctBy(o => o.Id).ToDictionary(o => o.Id);
        foreach (var line in network.Lines)
        {
            var path = "network/" + line.Id;
            if (!Identifier().IsMatch(line.Id) || !lineIds.Add(line.Id)) error(path, $"Invalid or duplicate line ID '{line.Id}'.");
            if (string.IsNullOrWhiteSpace(line.Title) || line.Title.Length > 60) error(path, "A line title has 1–60 characters.");
            if (string.IsNullOrWhiteSpace(line.Code) || line.Code.Length > 3 || !codes.Add(line.Code)) error(path, "A line code has 1–3 characters and is unique.");
            if (line.Summary is { } summary && (string.IsNullOrWhiteSpace(summary) || summary.Length > 300)) error(path, "A line summary has 1–300 characters.");
            if (line.ObjectiveIds.Length == 0 || line.ObjectiveIds.Distinct().Count() != line.ObjectiveIds.Length || line.ObjectiveIds.Any(id => !objectives.ContainsKey(id)))
            {
                error(path, "A line needs stops that resolve in this pack, each at most once.");
                continue;
            }
            foreach (var (previous, stop) in line.ObjectiveIds.Zip(line.ObjectiveIds.Skip(1)))
                if (!DependsOn(objectives, stop, previous)) error(path, $"'{stop}' follows '{previous}' on this line, so '{previous}' must be one of its direct or indirect prerequisites.");
        }
        var drawn = network.Lines.SelectMany(l => l.ObjectiveIds).ToHashSet();
        foreach (var id in objectives.Keys.Where(id => !drawn.Contains(id))) error(id, "Every objective must be on at least one line.");
    }

    // Tolerates unknown IDs and cycles, which are reported elsewhere.
    private static bool DependsOn(Dictionary<string, Objective> objectives, string stop, string earlier)
    {
        var seen = new HashSet<string>();
        bool Visit(string id) => objectives.TryGetValue(id, out var objective)
            && objective.Prerequisites.Any(p => p == earlier || (seen.Add(p) && Visit(p)));
        return Visit(stop);
    }

    public const int MaxCrossCheckCombinations = 256;

    private static void ValidateCrossCheck(Pack pack, Question q, HashSet<string> objectiveIds, Action<string, string> error)
    {
        if (q.CrossCheck is not { } check) { error(q.Id, "A cross-check question needs its crossCheck contents."); return; }
        if (q.ObjectiveIds.Length != 1) error(q.Id, "A cross-check belongs to exactly one objective.");
        else if (pack.Questions.Any(other => other.Id != q.Id && other.Kind == QuestionKind.CrossCheck && other.ObjectiveIds.Contains(q.ObjectiveIds[0])))
            error(q.Id, "An objective has at most one cross-check.");
        if (q.ScenarioId is not null) error(q.Id, "A cross-check cannot belong to a scenario.");
        if (q.Options.Length > 0 || q.SelectCount != 0) error(q.Id, "A cross-check keeps its options in its slots.");
        if (check.Minutes is < 1 or > 600) error(q.Id, "Cross-check minutes must be 1–600.");
        var slots = q.Slots.DistinctBy(s => s.Id).ToDictionary(s => s.Id);
        if (check.Parts.Length is < 2 or > 4 || check.Parts.Length != q.Slots.Length || !check.Parts.Select(p => p.SlotId).ToHashSet().SetEquals(slots.Keys))
        {
            error(q.Id, "A cross-check has 2–4 parts, exactly one for each slot.");
            return;
        }
        foreach (var part in check.Parts)
        {
            var path = $"{q.Id}.{part.SlotId}";
            var options = slots[part.SlotId].Options.Select(o => o.Id).ToHashSet();
            if (options.Count is < 2 or > 4) error(path, "Each part offers 2–4 options.");
            if (!options.SetEquals(part.Feedback.Keys) || part.Feedback.Values.Any(string.IsNullOrWhiteSpace)) error(path, "Every option needs feedback.");
            if (part.AfterByOption?.Keys.Any(id => !options.Contains(id)) == true) error(path, "afterByOption names an unknown option.");
            if (!Identifier().IsMatch(part.Language)) error(path, "Use a lowercase language ID.");
            if (part.ObjectiveIds.Length == 0 || part.ObjectiveIds.Distinct().Count() != part.ObjectiveIds.Length || part.ObjectiveIds.Any(id => !objectiveIds.Contains(id)))
                error(path, "Part objectives must be nonempty, distinct, and resolve in this pack.");
            if (part.ObjectiveIds.Intersect(q.ObjectiveIds).Any()) error(path, "A part gives evidence for its own skill, not for the interchange.");
        }
        if (check.Columns.Length is < 1 or > 6 || check.Columns.Distinct().Count() != check.Columns.Length || check.Columns.Any(string.IsNullOrWhiteSpace))
            error(q.Id, "Use 1–6 distinct result columns.");
        var columns = check.Columns.ToHashSet();
        var situations = check.Situations.Select(s => s.Id).ToHashSet();
        if (check.Situations.Length is < 1 or > 8 || situations.Count != check.Situations.Length || situations.Any(id => !Identifier().IsMatch(id))
            || check.Situations.Any(s => string.IsNullOrWhiteSpace(s.Title) || !columns.SetEquals(s.Expected.Keys)))
            error(q.Id, "Use 1–8 situations with distinct IDs, a title and one expected value for each column.");
        var combinations = check.Parts.Aggregate(1L, (total, p) => total * slots[p.SlotId].Options.Length);
        if (combinations > MaxCrossCheckCombinations) { error(q.Id, $"At most {MaxCrossCheckCombinations} combinations of options are supported."); return; }

        var rows = new Dictionary<string, Outcome>();
        foreach (var outcome in check.Outcomes)
        {
            if (!slots.Keys.ToHashSet().SetEquals(outcome.Choice.Keys) || outcome.Choice.Any(c => !slots[c.Key].Options.Any(o => o.Id == c.Value)))
            { error(q.Id, "An outcome must choose one known option for every part."); return; }
            if (!rows.TryAdd(CrossCheckRunner.Key(outcome.Choice), outcome)) { error(q.Id, "Two outcomes describe the same combination."); return; }
            if (outcome.Results.Length != situations.Count || !situations.SetEquals(outcome.Results.Select(r => r.SituationId))
                || outcome.Results.Any(r => !Enum.IsDefined(r.Status) || r.Cells.Keys.Any(c => !columns.Contains(c))
                    || (r.Status != SituationStatus.Crashed && !columns.SetEquals(r.Cells.Keys))))
            { error(q.Id, "An outcome needs one result for every situation, with a value for each column unless it crashed."); return; }
        }
        if (rows.Count != combinations) { error(q.Id, $"Outcomes must cover all {combinations} combinations; {rows.Count} are present."); return; }

        // These two rules make "this skill held" the same as "this slot matches the key", so a run needs no extra diagnosis.
        if (q.Grading.Matches is not { } key || !rows.TryGetValue(CrossCheckRunner.Key(key), out var solved)) return; // Reported with the slot keys.
        static bool AllRight(Outcome o) => o.Results.All(r => r.Status == SituationStatus.Right);
        if (!AllRight(solved)) error(q.Id, "The combination in the key must be right in every situation.");
        if (rows.Values.Count(AllRight) > (AllRight(solved) ? 1 : 0)) error(q.Id, "Only the combination in the key may be right in every situation.");
    }
}
