using System.Text.Json.Serialization;

namespace LearnForge.Core;

// Makes a sequence question a program whose lines the learner puts in order. Before is the fixed line above them.
// Mistakes, by option ID, explain the first wrong line and are sent only with a verdict.
public sealed record LineOrder(
    Dictionary<string, OrderMistake> Mistakes,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Before = null);
