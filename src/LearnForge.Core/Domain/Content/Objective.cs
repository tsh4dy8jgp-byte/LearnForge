using System.Text.Json.Serialization;

namespace LearnForge.Core;

public sealed record Objective(
    string Id,
    string Title,
    string[] Prerequisites,
    // One or two sentences shown on the map, mainly for planned stops that have no lesson yet.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Summary = null,
    // A course is finished without it: goals, next steps and routes leave it out, and it never holds up a later objective.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Optional = false);
