namespace LearnForge.Core;

public sealed record Outcome(
    Dictionary<string, string> Choice,
    SituationResult[] Results);
