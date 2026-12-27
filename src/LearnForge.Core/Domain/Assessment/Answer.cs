using System.Text.Json.Serialization;

namespace LearnForge.Core;

// Selection kinds use Selected or Slots; Numeric, CodeOutput and ShortAnswer use Text; CaseLab uses Cases; Writing uses Strokes.
// The later fields are omitted when null, so answers and request fingerprints stored before they existed read back the same.
public sealed record Answer(
    string[] Selected,
    Dictionary<string, string> Slots,
    string? Text = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Confidence? Confidence = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TestCase[]? Cases = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] StrokePoint[][]? Strokes = null)
{
    // Confidence alone is not an answer.
    [JsonIgnore]
    public bool HasResponse => Selected.Length > 0 || Slots.Count > 0 || !string.IsNullOrWhiteSpace(Text) || Cases is { Length: > 0 } || Strokes is { Length: > 0 };
}
