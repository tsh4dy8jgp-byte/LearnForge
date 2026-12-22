using System.Text.Json.Serialization;

namespace LearnForge.Core;

public sealed record DesignMap(
    int Width,
    int Height,
    MapLine[] Lines,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string, MapLabel>? Labels = null);
