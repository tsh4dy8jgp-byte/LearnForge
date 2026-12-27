namespace LearnForge.Core;

public sealed record CrossCheckResult(
    bool Passed,
    SituationResult[] Situations,
    CrossCheckPartResult[] Parts);
