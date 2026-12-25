using System.Text.Json.Serialization;

namespace LearnForge.Core;

// A topic, a project (a topic wider than one column) or an exam on a block map. It names an objective or a blueprint, never both.
public sealed record DesignBlock(
    int Column,
    int Row,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ObjectiveId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? BlueprintId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Title = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int Width = 0,
    // Exams only: the objectives and exams that are best done first. A topic takes this from the pack.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[]? After = null,
    // Blocks of the same part that a line comes from. Without it, the lines follow what the block comes after.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[]? Lines = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DesignPicture? Picture = null);
