using System.Text.Json.Serialization;

namespace LearnForge.Core;

public sealed record Objective(
    string Id,
    string Title,
    string[] Prerequisites,
    // One or two sentences shown on the map, mainly for planned stops that have no lesson yet.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Summary = null);
