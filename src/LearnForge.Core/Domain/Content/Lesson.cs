using System.Text.Json.Serialization;

namespace LearnForge.Core;

public sealed record Lesson(
    string Id,
    string Title,
    string Summary,
    string[] ObjectiveIds,
    ContentBlock[] Blocks,
    // Used only for route estimates.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Minutes = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LessonRole? Role = null);
