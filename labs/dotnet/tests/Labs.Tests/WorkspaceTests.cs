using Labs.Engine;
using NUnit.Framework;

namespace Labs.Tests;

public class WorkspaceTests
{
    private const string Solution = """
        public static class Code
        {
            public static int Answer()
            {
                // lab:begin Step 1: return the answer.
                return 42;
                // lab:end
            }
        }
        """;
    private const string Check = """
        using Labs.Checks;
        public static class Step1 { public static void Run() => Check.Equal(42, Code.Answer(), "the answer", "Answer"); }
        """;

    [Test]
    public void A_starter_has_the_todo_and_not_the_answer()
    {
        var starter = Markers.Starter(Solution, "Code.cs");
        Assert.That(starter, Does.Contain("// TODO Step 1: return the answer.").And.Contain("throw new NotImplementedException();"));
        Assert.That(starter, Does.Not.Contain("42").And.Not.Contain("lab:"));
        Assert.That(Markers.Solution(Solution), Does.Contain("return 42;").And.Not.Contain("lab:"));
    }

    [Test]
    public void Given_lines_replace_the_answer_in_code_and_xml()
    {
        var starter = Markers.Starter("<a>\r\n  <!-- lab:begin Fill in b. -->\r\n  <!-- lab:give <b /> -->\r\n  <b>1</b>\r\n  <!-- lab:end -->\r\n</a>", "x.xml");
        Assert.That(starter, Is.EqualTo("<a>\n  <!-- TODO Fill in b. -->\n  <b />\n</a>"));
    }

    [Test]
    public async Task Starting_twice_never_overwrites_the_learners_files()
    {
        using var kit = new TestKit(Solution, Check);
        await kit.Command("start", "small");
        File.WriteAllText(kit.CodeFile, "my work");
        var (code, text) = await kit.Command("start", "small");
        Assert.That(code, Is.Zero);
        Assert.That(text, Does.Contain("already started. Nothing was changed."));
        Assert.That(File.ReadAllText(kit.CodeFile), Is.EqualTo("my work"));
    }

    [Test]
    public async Task A_deleted_file_comes_back_without_touching_the_others()
    {
        using var kit = new TestKit(Solution, Check);
        await kit.Command("start", "small");
        File.WriteAllText(Path.Combine(kit.Work, "Notes.cs"), "// mine");
        File.Delete(kit.CodeFile);
        await kit.Command("start", "small");
        Assert.That(File.Exists(kit.CodeFile));
        Assert.That(File.ReadAllText(Path.Combine(kit.Work, "Notes.cs")), Is.EqualTo("// mine"));
    }

    [Test]
    public async Task Starting_again_keeps_every_earlier_version()
    {
        using var kit = new TestKit(Solution, Check);
        await kit.Command("start", "small");
        string[] versions = [.. Enumerable.Range(1, 40).Select(i => "version " + i)];
        foreach (var version in versions)
        {
            File.WriteAllText(kit.CodeFile, version);
            await kit.Command("start", "small", "--again");
            Assert.That(File.ReadAllText(kit.CodeFile), Does.Contain("TODO"));
        }
        var kept = Directory.GetDirectories(kit.Kit.WorkFolder, "small.old*").Select(d => File.ReadAllText(Path.Combine(d, "Code.cs")));
        Assert.That(kept, Is.EquivalentTo(versions));
    }

    [Test]
    public void A_fingerprint_changes_with_the_contents_and_not_with_a_build()
    {
        using var kit = new TestKit(Solution, Check);
        new Workspace(kit.Kit).Start(kit.Lab);
        var before = Workspace.Fingerprint(kit.Work);
        Directory.CreateDirectory(Path.Combine(kit.Work, "obj"));
        File.WriteAllText(Path.Combine(kit.Work, "obj", "x.cs"), "x");
        File.SetLastWriteTimeUtc(kit.CodeFile, DateTime.UtcNow.AddHours(1));
        Assert.That(Workspace.Fingerprint(kit.Work), Is.EqualTo(before));
        File.AppendAllText(kit.CodeFile, " ");
        Assert.That(Workspace.Fingerprint(kit.Work), Is.Not.EqualTo(before));
    }
}
