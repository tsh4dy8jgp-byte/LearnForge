using System.Text.Json.Serialization;

namespace LearnForge.Core;

// One message between two actors, counted from 0. The same actor twice means that nothing is sent.
public sealed record FlowStep(
    int From,
    int To,
    string Message,
    int Part,
    string Title,
    string Text,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Code = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] FlowCard? Card = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? QuestionId = null);
