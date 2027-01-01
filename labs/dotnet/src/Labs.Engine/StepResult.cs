namespace Labs.Engine;

/// <summary>What both front ends show for one step.</summary>
public sealed record StepResult(
    int Number,
    string Title,
    StepStatus Status,
    string? Expected = null,
    string? Actual = null,
    string? Look = null,
    string[]? Compiler = null,
    string? Output = null);
