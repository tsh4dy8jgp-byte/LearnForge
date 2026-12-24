using System.Text.Json.Serialization;

namespace LearnForge.Core;

// One run of the program. Source replaces the walk's program for this case.
public sealed record WalkCase(
    string Title,
    WalkStep[] Steps,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Source = null);
