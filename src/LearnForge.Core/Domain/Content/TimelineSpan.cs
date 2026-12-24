using System.Text.Json.Serialization;

namespace LearnForge.Core;

// Code is the technical name, which the view without code leaves out.
public sealed record TimelineSpan(
    string Title,
    decimal Start,
    decimal Seconds,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Code = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Note = null);
