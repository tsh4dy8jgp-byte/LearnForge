using System.Text.Json.Serialization;

namespace LearnForge.Core;

// Learner-facing part of a line order: no mistakes, because they describe the key.
public sealed record LineOrderView(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Before = null)
{
    public static LineOrderView? From(LineOrder? order) => order is null ? null : new(order.Before);
}
