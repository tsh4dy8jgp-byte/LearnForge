using System.Text.Json.Serialization;

namespace LearnForge.Core;

// A small drawing in a box of 96 by 48: SVG path data only, in two strengths and two colours.
public sealed record DesignPicture(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Line = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Fill = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? AccentLine = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? AccentFill = null);
