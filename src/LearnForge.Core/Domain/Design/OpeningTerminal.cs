using System.Text.Json.Serialization;

namespace LearnForge.Core;

// One line of a terminal. A command follows a prompt; a reply may begin with a marked word.
public sealed record OpeningTerminal(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Command = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Marked = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Text = null);
