using Labs.Engine;

namespace Labs.Page;

/// <summary>What the page shows of one lab: every title, but the instruction of the present step only.</summary>
public sealed record LabView(
    LabRow Lab,
    string[] StepTitles,
    int? Step,
    string? Instruction,
    bool Challenge,
    string? File,
    string[] Hints,
    int HintTotal,
    string? Saved,
    IReadOnlyList<ReasonState> Reasons);
