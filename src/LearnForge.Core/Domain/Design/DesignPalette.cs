using System.Text.Json.Serialization;

namespace LearnForge.Core;

public sealed record DesignPalette(
    DesignColors Light,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DesignColors? Dark = null);
