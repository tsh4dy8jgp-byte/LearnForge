namespace LearnForge.Core;

public sealed record CrossCheckPartView(
    string SlotId,
    string[] ObjectiveIds,
    string Language,
    string Before,
    string After,
    Dictionary<string, string>? AfterByOption = null);
