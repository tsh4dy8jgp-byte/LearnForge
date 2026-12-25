using System.Text.Json.Serialization;

namespace LearnForge.Core;

// One entry of a topic tree. A branch holds further entries; a group holds the objectives shown as cards.
public sealed record DesignTopic(
    string Title,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DesignTopic[]? Topics = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[]? ObjectiveIds = null,
    // Only for the blocks view: the page that shows this entry and everything below it.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DesignScreen? Screen = null);
