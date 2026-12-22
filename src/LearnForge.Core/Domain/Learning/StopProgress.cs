namespace LearnForge.Core;

// Detour: the latest countable evidence for the objective was wrong. StopsAway counts unmet stops before this one.
public sealed record StopProgress(
    string ObjectiveId,
    StopState State,
    bool Detour,
    int StopsAway);
