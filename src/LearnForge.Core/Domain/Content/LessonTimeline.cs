using System.Text.Json.Serialization;

namespace LearnForge.Core;

public sealed record LessonTimeline(
    TimelineSpan[] Spans,
    TimelineAsk[] Asks,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? AsksLabel = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? NoteLabel = null);
