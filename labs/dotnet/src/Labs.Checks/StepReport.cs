namespace Labs.Checks;

/// <summary>What the runner tells the engine about one step, as JSON in a file.</summary>
public sealed record StepReport(
    StepOutcome Outcome,
    string? Expected = null,
    string? Actual = null,
    string? Look = null,
    bool TestFailed = false);
