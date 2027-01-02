namespace Labs.Engine;

/// <summary>The contents of a lab.json file.</summary>
public sealed record LabDefinition(
    string Title,
    string Stop,
    int Minutes,
    LabStep[] Steps,
    PlantedMistake[] Mistakes,
    bool Refresher = false);
