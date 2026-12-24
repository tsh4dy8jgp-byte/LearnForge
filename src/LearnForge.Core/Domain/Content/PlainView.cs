using System.Text.Json.Serialization;

namespace LearnForge.Core;

// What a code block says to a reader who chose to read without code.
public sealed record PlainView(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Text = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PlainBar[]? Bars = null);
