namespace LearnForge.Core;

public sealed record SituationResult(
    string SituationId,
    SituationStatus Status,
    Dictionary<string, string> Cells);
