namespace LearnForge.Core;

// The learner designs test cases for a rule. Nothing is executed: Rows give the right outcome for every input on offer, and
// each fault lists the inputs that a broken version gets wrong. A case catches a fault when its expected outcome is right
// and the broken version would give another one.
public sealed record CaseLab(
    string InputLabel,
    string OutcomeLabel,
    string[] Outcomes,
    CaseRow[] Rows,
    PlantedFault[] Faults,
    int MaxCases);
