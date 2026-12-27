namespace LearnForge.Core;

// What a learner may see before running a cross-check. Outcomes and feedback are deliberately absent.
public sealed record CrossCheckView(
    CrossCheckPartView[] Parts,
    string[] Columns,
    Situation[] Situations,
    int? Minutes)
{
    public static CrossCheckView? From(CrossCheck? check) => check is null ? null : new(
        check.Parts.Select(p => new CrossCheckPartView(p.SlotId, p.ObjectiveIds, p.Language, p.Before, p.After, p.AfterByOption)).ToArray(),
        check.Columns, check.Situations, check.Minutes);
}
