using System.Text.Json.Serialization;

namespace LearnForge.Core;

// Before and After are the code around the gap; AfterByOption replaces After for options that need different code.
public sealed record CrossCheckPart(
    string SlotId,
    string[] ObjectiveIds,
    string Language,
    string Before,
    string After,
    Dictionary<string, string> Feedback,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string, string>? AfterByOption = null);
