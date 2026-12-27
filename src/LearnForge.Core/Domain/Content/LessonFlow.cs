using System.Text.Json.Serialization;

namespace LearnForge.Core;

// Who sends what to whom, message by message.
public sealed record LessonFlow(
    string[] Actors,
    string[] Parts,
    FlowCase[] Cases,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CasesLabel = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CodeLabel = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CardLabel = null);
