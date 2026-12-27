using System.Text.Json.Serialization;

namespace LearnForge.Core;

// The picture at the top of a subject screen. The app draws each kind; a design only fills in the words. Exactly one is set.
public sealed record DesignOpening(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] OpeningAnswer? Answer = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] OpeningRequest[]? Requests = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] OpeningSource? Source = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] OpeningComparison? Comparison = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] OpeningCurves? Curves = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] OpeningTerminal[]? Terminal = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] OpeningForm? Form = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] OpeningNetwork? Network = null);
