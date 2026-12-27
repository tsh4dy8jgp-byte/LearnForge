namespace LearnForge.Core;

// Two error curves: one keeps falling, the other rises again. Only the words change.
public sealed record OpeningCurves(
    string Stop,
    string Rising,
    string Falling,
    string Description);
