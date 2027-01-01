namespace Labs.Page;

/// <summary>One lab in the list of the page.</summary>
public sealed record LabRow(
    string Name,
    string Title,
    int Minutes,
    bool Refresher,
    bool Started,
    bool Done,
    int Passed,
    int Steps);
