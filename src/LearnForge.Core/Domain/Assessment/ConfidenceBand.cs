namespace LearnForge.Core;

// How often answers given with one level of confidence were fully correct.
public sealed record ConfidenceBand(
    Confidence Confidence,
    int Answered,
    int Correct);
