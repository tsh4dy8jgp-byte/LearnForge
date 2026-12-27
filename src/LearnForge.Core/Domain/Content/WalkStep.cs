using System.Text.Json.Serialization;

namespace LearnForge.Core;

// One step of a code walk. The author works out every value and output; nothing runs. Lines count from 1.
public sealed record WalkStep(
    int Line,
    int Part,
    string Title,
    string Text,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int[]? Skipped = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] WalkValue[]? Values = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Output = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Total = null,
    // The total is not what it should be.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? Wrong = null,
    // A question to answer before the step is explained. Its key stays on the server.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? QuestionId = null);
