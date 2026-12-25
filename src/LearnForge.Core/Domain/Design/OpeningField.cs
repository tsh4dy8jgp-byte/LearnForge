using System.Text.Json.Serialization;

namespace LearnForge.Core;

// One field of a form.
public sealed record OpeningField(
    string Name,
    string Value,
    string Result,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Doubtful = false);
