namespace Labs.Engine;

/// <summary>A question about a step that passes. Model is null until the learner has written a sentence.</summary>
public sealed record ReasonState(
    int Step,
    string Question,
    string? Answer,
    string? Model);
