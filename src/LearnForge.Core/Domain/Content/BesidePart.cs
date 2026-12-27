using System.Text.Json.Serialization;

namespace LearnForge.Core;

// Text next to the following Lines of the program. A key part is the one sentence to remember about them.
public sealed record BesidePart(
    int Lines,
    string Text,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Title = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? Key = null);
