using System.Text.Json.Serialization;

namespace LearnForge.Core;

// One part of a block map: a panel in its own colours with blocks on a grid of eight columns.
public sealed record DesignStage(
    string Id,
    // A few words for the short list of parts above the map.
    string Short,
    string Title,
    string Rule,
    DesignGround Ground,
    DesignBlock[] Blocks,
    // The first blocks of the first row are joined, because they are best done one after another.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int InOneRow = 0);
