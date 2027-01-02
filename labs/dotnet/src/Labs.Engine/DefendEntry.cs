namespace Labs.Engine;

/// <summary>One "Defend it" card for a stop, with the learner's own spoken notes and self-score.</summary>
public sealed record DefendEntry(
    string CardId,
    string Stop,
    string Prompt,
    string Model,
    string? Answer,
    int? Score);
