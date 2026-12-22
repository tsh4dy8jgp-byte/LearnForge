namespace LearnForge.Api.Contracts.Attempts;

// What a run's response event keeps, so replaying the request returns the same body.
public sealed record StoredRun(
    RunRequest Request,
    RunResultDto Result);
