namespace LearnForge.Api.Contracts.Attempts;

public sealed record RunSituationDto(
    string Id,
    SituationStatus Status,
    Dictionary<string, string> Cells);
