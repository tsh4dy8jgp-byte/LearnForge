namespace Labs.Engine;

/// <summary>
/// One instruction with one observable result. The check is the class StepN in check.cs, or Tests when the learner writes tests.
/// Final marks the steps of a refresher that --skip-ahead runs without the others.
/// </summary>
public sealed record LabStep(
    string Title,
    string Instruction,
    string File,
    string[] Hints,
    int Seconds = 20,
    bool Challenge = false,
    bool Final = false,
    TestsCheck? Tests = null);
