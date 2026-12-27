using System.Text.Json.Serialization;

namespace LearnForge.Core;

// A point with an objective is a stop; the others are bends and ends.
public sealed record MapPoint(
    int X,
    int Y,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ObjectiveId = null);
