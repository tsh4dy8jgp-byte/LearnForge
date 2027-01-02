namespace Labs.Engine;

public sealed record Lab(
    string Name,
    string Folder,
    LabDefinition Definition)
{
    public string SolutionFolder => Path.Combine(Folder, "solution");
    public string CheckFile => Path.Combine(Folder, "check.cs");
}
