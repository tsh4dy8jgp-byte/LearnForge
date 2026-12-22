using System.Text.Json.Serialization;

namespace LearnForge.Core;

public sealed record Grade(
    decimal Earned,
    decimal Possible,
    bool FullyCorrect,
    string[] Correct,
    Dictionary<string, string>? Matches,
    string Explanation,
    // Labs and writing explain themselves line by line.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GradeDetail[]? Details = null);
