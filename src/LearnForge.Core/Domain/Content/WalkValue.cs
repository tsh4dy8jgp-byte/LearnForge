using System.Text.Json.Serialization;

namespace LearnForge.Core;

// Something the program remembers at this step, for example an entry in a dictionary.
public sealed record WalkValue(
    string Name,
    string Value,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? Changed = null);
