namespace LearnForge.Core;

// A point on the writing square: 0–1000 from the left and from the top.
public sealed record StrokePoint(
    int X,
    int Y);
