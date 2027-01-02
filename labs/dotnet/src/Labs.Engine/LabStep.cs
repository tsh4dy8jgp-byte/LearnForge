namespace Labs.Engine;

/// <summary>
/// One instruction with one observable result. The check is the class StepN in check.cs, or Tests when the learner writes tests.
/// Memory marks the last step of a language lab: a method written from an empty file.
/// Final marks the steps of a refresher that --skip-ahead runs without the others. Review names the stop to go back to after an exam.
/// </summary>
public sealed record LabStep(
    string Title,
    string Instruction,
    string File,
    string[] Hints,
    int Seconds = 20,
    bool Challenge = false,
    bool Final = false,
    TestsCheck? Tests = null,
    string? Review = null,
    StepReason? Reason = null,
    bool Memory = false);
