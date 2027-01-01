using Labs.Engine;
using NUnit.Framework;

namespace Labs.Tests;

public class ExamTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2027, 2, 1, 9, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private const string Good = "public static class Code { public static int One() => 1; }";
    private TestKit kit = null!;
    private Clock clock = null!;
    private ExamDesk desk = null!;
    private Exam exam = null!;

    [SetUp]
    public void Create()
    {
        kit = new TestKit("""
            public static class Code
            {
                public static int One()
                {
                    // lab:begin Step 1
                    return 1;
                    // lab:end
                }
            }
            """, """
            using Labs.Checks;
            public static class Step1 { public static void Run() => Check.Equal(1, Code.One(), "one", "One"); }
            """, [TestKit.Step() with { Review = "events" }]);
        var folder = Directory.CreateDirectory(Path.Combine(kit.Kit.ExamsFolder, "trial")).FullName;
        File.WriteAllText(Path.Combine(folder, "exam.json"), """{ "title": "Trial", "minutes": 45, "tasks": ["task"] }""");
        foreach (var file in Directory.GetFiles(kit.Lab.Folder, "*", SearchOption.AllDirectories))
        {
            var copy = Path.Combine(folder, "task", Path.GetRelativePath(kit.Lab.Folder, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }
        clock = new Clock();
        desk = new ExamDesk(kit.Kit, new LabChecker(kit.Kit), clock);
        exam = kit.Kit.FindExam("trial");
    }

    [TearDown]
    public void Remove() => kit.Dispose();

    private string CodeFile => Path.Combine(desk.FolderOf(exam, exam.Tasks[0]), "Code.cs");

    [Test]
    public async Task A_check_in_time_counts_even_when_the_finish_comes_later()
    {
        desk.Start(exam);
        File.WriteAllText(CodeFile, Good);
        clock.Now = clock.Now.AddMinutes(44);
        await desk.Check();
        clock.Now = clock.Now.AddMinutes(30);
        var (_, report, file) = await desk.Finish();
        Assert.That(report, Does.Contain("**1 of 1 steps done.**").And.Contain("Nothing to review."));
        Assert.That(File.ReadAllText(file), Is.EqualTo(report));
    }

    [Test]
    public async Task Work_after_the_deadline_does_not_count()
    {
        desk.Start(exam);
        clock.Now = clock.Now.AddMinutes(45);
        File.WriteAllText(CodeFile, Good);
        Assert.That(async () => await desk.Check(), Throws.TypeOf<LabException>().With.Message.Contains("The time is over"));
        var (_, report, _) = await desk.Finish();
        Assert.That(report, Does.Contain("**0 of 1 steps done.**").And.Contain("No check was made in time"));
        Assert.That(report, Does.Contain("/courses/dotnet-test-automation/stops/events)"));
    }

    [Test]
    public async Task Finishing_in_time_checks_the_files_once_more()
    {
        desk.Start(exam);
        File.WriteAllText(CodeFile, Good);
        Assert.That((await desk.Finish()).Report, Does.Contain("**1 of 1 steps done.**"));
    }

    [Test]
    public void Hints_and_solutions_are_locked_until_the_deadline()
    {
        desk.Start(exam);
        Assert.That(desk.RequireNoExam, Throws.TypeOf<LabException>().With.Message.Contains("locked"));
        clock.Now = clock.Now.AddMinutes(46);
        Assert.That(desk.RequireNoExam, Throws.Nothing);
    }

    [Test]
    public async Task Both_front_ends_lock_hints_and_solutions()
    {
        await kit.Command("start", "small");
        await kit.Command("exam", "trial", "--start");
        foreach (var command in new[] { "hint small", "solution small" })
        {
            var (code, text) = await kit.Command(command.Split(' '));
            Assert.That((code, text.Contains("locked")), Is.EqualTo((2, true)), command);
        }
        Assert.That((await kit.Command("exam", "trial", "--start")).Text, Does.Contain("is not finished"));
        Assert.That((await kit.Command("exam", "finish")).Code, Is.Zero);
        Assert.That((await kit.Command("solution", "small")).Code, Is.Zero);
    }

    [Test]
    public async Task Naming_an_exam_does_not_start_the_clock()
    {
        Assert.That((await kit.Command("exam", "trial")).Text, Does.Contain("Start the clock with"));
        Assert.That(desk.State, Is.Null);
    }

    [Test]
    public async Task A_second_attempt_keeps_the_files_of_the_first()
    {
        desk.Start(exam);
        File.WriteAllText(CodeFile, "first");
        await desk.Finish();
        clock.Now = clock.Now.AddDays(1);
        desk.Start(exam);
        Assert.That(File.ReadAllText(CodeFile), Does.Contain("TODO"));
        var kept = Directory.GetDirectories(Path.Combine(kit.Kit.WorkFolder, "exams"), "trial.old-*").Single();
        Assert.That(File.ReadAllText(Path.Combine(kept, "task", "Code.cs")), Is.EqualTo("first"));
    }
}
