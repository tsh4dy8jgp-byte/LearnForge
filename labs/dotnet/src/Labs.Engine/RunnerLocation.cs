namespace Labs.Engine;

/// <summary>The program that runs learner code. It is always another process.</summary>
public sealed class RunnerLocation
{
#if DEBUG
    private const string Configuration = "Debug";
#else
    private const string Configuration = "Release";
#endif

    public RunnerLocation(Kit kit)
    {
        var folder = Path.Combine(kit.Root, "src", "Labs.Runner", "bin", Configuration, "net10.0");
        (Program, References) = (Path.Combine(folder, "Labs.Runner.dll"), Path.Combine(folder, "references.txt"));
        if (!File.Exists(Program) || !File.Exists(References)) throw new LabException("The lab runner is missing. Run: lab setup");
    }

    public string Program { get; }
    public string References { get; }
    /// <summary>The dotnet that runs this program also starts the runner.</summary>
    public string Host { get; } = Path.GetFileNameWithoutExtension(Environment.ProcessPath) is "dotnet" ? Environment.ProcessPath! : "dotnet";
}
