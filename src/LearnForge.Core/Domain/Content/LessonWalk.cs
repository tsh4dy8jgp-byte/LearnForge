using System.Text.Json.Serialization;

namespace LearnForge.Core;

// A program explained line by line. Several cases show the same program with other inputs.
public sealed record LessonWalk(
    CodeSample Code,
    string[] Parts,
    WalkCase[] Cases,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CasesLabel = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ValuesLabel = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OutputLabel = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? TotalLabel = null);
