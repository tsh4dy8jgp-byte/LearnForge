using System.Text.Json.Serialization;

namespace LearnForge.Core;

// Order matters. An objective on two or more lines is an interchange. A planned line is drawn on the map as coming later;
// it may leave from an open interchange, but the stops that only planned lines reach stay closed until the content exists.
public sealed record NetworkLine(
    string Id,
    string Title,
    string Code,
    string[] ObjectiveIds,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Summary = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Planned = false);
