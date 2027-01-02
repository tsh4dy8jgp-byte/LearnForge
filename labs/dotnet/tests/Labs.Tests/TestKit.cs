using System.Text.Json;
using Labs.Engine;

namespace Labs.Tests;

/// <summary>A kit with one small lab in a temporary folder. The runner is the real one.</summary>
internal sealed class TestKit : IDisposable
{
    private readonly ScratchFolder folder = new();

    public TestKit(string solution, string check, LabStep[]? steps = null, PlantedMistake[]? mistakes = null, bool refresher = false)
    {
        var lab = Directory.CreateDirectory(Path.Combine(folder.Path, "labs", "small")).FullName;
        Directory.CreateDirectory(Path.Combine(lab, "solution"));
        File.WriteAllText(Path.Combine(lab, "solution", "Code.cs"), solution);
        File.WriteAllText(Path.Combine(lab, "check.cs"), check);
        var definition = new LabDefinition("Small", "small", 5, steps ?? [Step()], mistakes ?? [], refresher);
        File.WriteAllText(Path.Combine(lab, "lab.json"), JsonSerializer.Serialize(definition, Kit.Json));
        File.WriteAllText(Path.Combine(folder.Path, "labs", "order.json"), """["small"]""");
        Kit = new Kit(Kit.Locate().Root, Path.Combine(folder.Path, "labs"), Path.Combine(folder.Path, "work"));
        Lab = Kit.Find("small");
    }

    public Kit Kit { get; }
    public Lab Lab { get; }
    public string Work => Kit.WorkOf(Lab);
    public string CodeFile => Path.Combine(Work, "Code.cs");

    public static LabStep Step(string title = "A step", int seconds = 20, bool final = false, TestsCheck? tests = null) =>
        new(title, "Do it.", "Code.cs", ["first hint", "second hint"], seconds, Final: final, Tests: tests);

    /// <summary>Checks this text as if the learner had written it.</summary>
    public Task<LabResult> Check(string code)
    {
        Directory.CreateDirectory(Work);
        File.WriteAllText(CodeFile, code);
        return new LabChecker(Kit).Check(Lab, Work);
    }

    public async Task<(int Code, string Text)> Command(params string[] args)
    {
        var output = new StringWriter();
        var code = await new Labs.Cli.CommandLine(Kit, output).Run(args);
        return (code, output.ToString().ReplaceLineEndings("\n"));
    }

    public void Dispose() => folder.Dispose();
}
