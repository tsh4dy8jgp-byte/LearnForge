namespace LearnForge.Core;

public sealed record MapLine(
    string LineId,
    string Color,
    MapPoint[] Path);
