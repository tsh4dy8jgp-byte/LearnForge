using Labs.Engine;
using NUnit.Framework;

namespace Labs.Tests;

public class CommandTests
{
    private const string Solution = """
        public static class Code
        {
            public static int One()
            {
                // lab:begin Step 1
                return 1;
                // lab:end
            }

            public static int Two()
            {
                // lab:begin Step 2
                return 2;
                // lab:end
            }
        }
        """;
    private const string Checks = """
        using Labs.Checks;
        public static class Step1 { public static void Run() => Check.Equal(1, Code.One(), "one", "One"); }
        public static class Step2 { public static void Run() => Check.Equal(2, Code.Two(), "two", "Two"); }
        """;

    private static TestKit Two(bool refresher = false) => new(Solution, Checks, [TestKit.Step("first"), TestKit.Step("second", final: refresher)], refresher: refresher);

    [Test]
    public async Task Next_follows_the_last_check()
    {
        using var kit = Two();
        Assert.That((await kit.Command("start", "small")).Text, Does.Contain("step 1 of 2: first"));
        File.WriteAllText(kit.CodeFile, File.ReadAllText(kit.CodeFile).Replace("// TODO Step 1\n        throw new NotImplementedException();", "return 1;"));
        var (code, text) = await kit.Command("check");
        Assert.That((code, text.Contains("ok   1. first"), text.Contains("TODO 2. second")), Is.EqualTo((1, true, true)), text);
        Assert.That((await kit.Command("next")).Text, Does.Contain("step 2 of 2: second"));
        Assert.That((await kit.Command("list")).Text, Does.Contain("1/2  small"));
    }

    [Test]
    public async Task Hints_come_one_at_a_time_and_the_last_one_stays()
    {
        using var kit = Two();
        await kit.Command("start", "small");
        var hints = new List<string>();
        for (var i = 0; i < 3; i++) hints.Add((await kit.Command("hint")).Text.Trim());
        Assert.That(hints, Is.EqualTo(new[] { "Step 1, hint 1 of 2: first hint", "Step 1, hint 2 of 2: second hint", "Step 1, hint 2 of 2: second hint" }));
    }

    [Test]
    public async Task Skip_ahead_runs_only_the_final_steps_and_marks_the_refresher_as_done()
    {
        using var kit = Two(refresher: true);
        await kit.Command("start", "small");
        var (failed, _) = await kit.Command("check", "small", "--skip-ahead");
        File.WriteAllText(kit.CodeFile, File.ReadAllText(kit.CodeFile).Replace("// TODO Step 2\n        throw new NotImplementedException();", "return 2;"));
        var (code, text) = await kit.Command("check", "small", "--skip-ahead");
        Assert.That((failed, code), Is.EqualTo((1, 0)), text);
        Assert.That(text, Does.Not.Contain("first").And.Contain("this refresher is done"));
        Assert.That((await kit.Command("list")).Text, Does.Contain("done  small"));
    }

    [Test]
    public async Task Only_refreshers_can_be_skipped_ahead()
    {
        using var kit = Two();
        await kit.Command("start", "small");
        Assert.That(await kit.Command("check", "small", "--skip-ahead"), Is.EqualTo((2, "Only refreshers can be skipped ahead.\n")));
    }

    [TestCase("check small", "Start it first. Run: lab start small")]
    [TestCase("start smal", "There is no lab called \"smal\". Did you mean small?")]
    [TestCase("start ../small", "There is no lab called \"../small\". Run: lab list")]
    [TestCase("chekc", "There is no command \"chekc\". Run: lab help")]
    [TestCase("check small --agian", "lab check does not know --agian. Run: lab help")]
    [TestCase("next", "Start a lab first. Run: lab list")]
    public async Task Mistakes_get_one_helpful_sentence(string command, string says)
    {
        using var kit = Two();
        Assert.That(await kit.Command(command.Split(' ')), Is.EqualTo((2, says + "\n")));
    }

    [Test]
    public async Task The_solution_is_printed_without_markers()
    {
        using var kit = Two();
        var (_, text) = await kit.Command("solution", "small");
        Assert.That(text, Does.Contain("// ----- Code.cs -----").And.Contain("return 2;").And.Not.Contain("lab:"));
    }

    [Test]
    public async Task A_damaged_progress_file_is_kept_aside()
    {
        using var kit = Two();
        await kit.Command("start", "small");
        File.WriteAllText(Path.Combine(kit.Kit.WorkFolder, "progress.json"), "{ broken");
        Assert.That((await kit.Command("list")).Code, Is.Zero);
        Assert.That(File.ReadAllText(Path.Combine(kit.Kit.WorkFolder, "progress.json.damaged")), Is.EqualTo("{ broken"));
    }

    [Test]
    public async Task Watch_checks_again_after_a_save_and_ends_when_the_lab_is_done()
    {
        using var kit = Two();
        await kit.Command("start", "small");
        var output = new StringWriter();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var watching = new Labs.Cli.CommandLine(kit.Kit, TextWriter.Synchronized(output)).Run(["watch"], limit.Token);
        while (!output.ToString().Contains("0 of 2 steps done")) await Task.Delay(50, limit.Token);
        File.WriteAllText(kit.CodeFile, Markers.Solution(Solution));
        Assert.That(await watching, Is.Zero, output.ToString());
        Assert.That(output.ToString(), Does.Contain("2 of 2 steps done"));
    }

    [Test]
    public async Task Defend_saves_notes_and_score_then_reveals_the_model()
    {
        using var kit = Two();
        using var folder = new ScratchFolder();
        var packFile = Path.Combine(folder.Path, "dotnet-test-automation.json");
        await File.WriteAllTextAsync(packFile, """
            {
              "flashcardDecks": [{
                "id": "week-1",
                "notes": [{
                  "id": "small-defend",
                  "objectiveIds": ["small"],
                  "tags": ["defend-it"],
                  "front": "Why isolate state?",
                  "back": "Answer: Keep state per test.\nBecause: Shared fields leak.\nTrade-off: Slight setup cost."
                }]
              }]
            }
            """);
        var desk = new LabDesk(kit.Kit);
        var before = desk.DefendCards("small", packFile);
        Assert.That(before, Has.Count.EqualTo(1));
        Assert.That(before[0].Prompt, Is.EqualTo("Why isolate state?"));
        Assert.That(before[0].Answer, Is.Null);
        Assert.That(before[0].Score, Is.Null);

        var saved = desk.SaveDefense("small", "Per-test state stops leaks", 2, packFile);
        Assert.That((saved.Answer, saved.Score), Is.EqualTo(("Per-test state stops leaks", 2)));
        Assert.That(saved.Model, Does.Contain("Shared fields leak."));

        var after = desk.DefendCards("small", packFile);
        Assert.That((after[0].Answer, after[0].Score), Is.EqualTo(("Per-test state stops leaks", 2)));
    }
}
