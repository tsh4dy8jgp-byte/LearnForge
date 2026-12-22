namespace LearnForge.Api.Contracts.Attempts;

// One outcome and the feedback for the chosen options only. The correct combination is never included.
public sealed record RunResultDto(
    int Revision,
    int Run,
    bool Passed,
    RunSituationDto[] Situations,
    CrossCheckPartResult[] Parts);
