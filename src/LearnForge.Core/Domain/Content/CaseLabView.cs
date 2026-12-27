namespace LearnForge.Core;

// What a learner may see before an answer is graded. Right outcomes and faults are deliberately absent.
public sealed record CaseLabView(
    string InputLabel,
    string OutcomeLabel,
    string[] Inputs,
    string[] Outcomes,
    int MaxCases,
    int FaultCount)
{
    public static CaseLabView? From(CaseLab? lab) => lab is null ? null : new(lab.InputLabel, lab.OutcomeLabel,
        lab.Rows.Select(r => r.Input).ToArray(), lab.Outcomes, lab.MaxCases, lab.Faults.Length);
}
