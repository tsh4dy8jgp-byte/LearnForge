using System.Text.Json.Serialization;

namespace LearnForge.Core;

// The strokes of one character in writing order, each as a line through its middle. The server compares a learner's strokes
// with them; the browser only draws. ShowCharacter prints the character beside the square, for copying instead of recall.
public sealed record WritingTask(
    string Character,
    string Language,
    StrokePoint[][] Strokes,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Reading = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool ShowCharacter = false);
