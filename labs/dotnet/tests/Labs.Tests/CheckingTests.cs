using System.Diagnostics;
using Labs.Engine;
using NUnit.Framework;

namespace Labs.Tests;

public class CheckingTests
{
    private const string Good = "public static class Code { public static int Answer() => 42; }";
    private const string AnswerCheck = """
        using Labs.Checks;
        public static class Step1 { public static void Run() => Check.Equal(42, Code.Answer(), "the answer", "Answer"); }
        """;

    [Test]
    public async Task A_right_answer_passes()
    {
        using var kit = new TestKit(Good, AnswerCheck);
        var result = await kit.Check(Good);
        Assert.That((result.Done, result.Passed), Is.EqualTo((true, 1)));
    }

    [Test]
    public async Task A_wrong_answer_says_what_was_expected_what_happened_and_where_to_look()
    {
        using var kit = new TestKit(Good, AnswerCheck);
        var step = (await kit.Check(Good.Replace("42", "41"))).Steps[0];
        Assert.That((step.Status, step.Expected, step.Actual, step.Look), Is.EqualTo((StepStatus.Missed, "the answer: 42", "41", "Answer")));
    }

    [Test]
    public async Task Output_keeps_letters_outside_ascii()
    {
        using var kit = new TestKit(Good, AnswerCheck);
        var step = (await kit.Check("public static class Code { public static int Answer() { Console.Write(\"café… Қазақ\"); return 1; } }")).Steps[0];
        Assert.That(step.Output, Does.Contain("café… Қазақ"));
    }

    [Test]
    public async Task A_compiler_error_is_explained_and_shown_in_the_original()
    {
        using var kit = new TestKit(Good, AnswerCheck);
        var result = await kit.Check("public static class Code\n{\n    public static int Answer() => 42\n}");
        var step = result.Steps[0];
        Assert.That(step.Status, Is.EqualTo(StepStatus.Missed));
        Assert.That(step.Actual, Is.EqualTo(CompileHelp.For("CS1002")));
        Assert.That(step.Look, Is.EqualTo("Code.cs, line 3"));
        Assert.That(step.Compiler, Has.Some.EqualTo("Code.cs(3): error CS1002: ; expected"));
    }

    [Test]
    public async Task A_missing_member_is_not_reported_as_broken_code()
    {
        using var kit = new TestKit(Good, AnswerCheck);
        var step = (await kit.Check("public static class Code { }")).Steps[0];
        Assert.That(step.Actual, Does.StartWith("Your code compiles, but this step cannot use it yet"));
        Assert.That(step.Compiler![0], Does.Contain("Answer"));
    }

    [Test]
    public async Task An_unfinished_later_step_does_not_hide_the_current_one()
    {
        var check = AnswerCheck + "\npublic static class Step2 { public static void Run() => Check.Equal(1, Code.Later(), \"later\", \"Later\"); }";
        using var kit = new TestKit(Good, check, [TestKit.Step("one"), TestKit.Step("two"), TestKit.Step("three")]);
        var result = await kit.Check(Good);
        Assert.That(result.Steps.Select(s => s.Status), Is.EqualTo(new[] { StepStatus.Passed, StepStatus.Missed, StepStatus.Waiting }));
        Assert.That(result.Current!.Number, Is.EqualTo(2));
    }

    [Test]
    public async Task A_part_that_is_not_written_yet_is_a_todo_with_its_line()
    {
        using var kit = new TestKit(Good, AnswerCheck);
        var step = (await kit.Check("public static class Code\n{\n    public static int Answer() => throw new NotImplementedException();\n}")).Steps[0];
        Assert.That((step.Status, step.Look), Is.EqualTo((StepStatus.Todo, "Code.cs, line 3")));
    }

    [Test]
    public async Task An_unexpected_exception_names_the_learners_line()
    {
        using var kit = new TestKit(Good, AnswerCheck);
        var step = (await kit.Check("public static class Code\n{\n    public static int Answer() =>\n        int.Parse(\"x\");\n}")).Steps[0];
        Assert.That(step.Actual, Does.StartWith("FormatException"));
        Assert.That(step.Look, Is.EqualTo("Code.cs, line 4"));
    }

    [Test]
    public async Task A_loop_that_never_ends_is_stopped()
    {
        using var kit = new TestKit(Good, AnswerCheck, [TestKit.Step(seconds: 2)]);
        var clock = Stopwatch.StartNew();
        var step = (await kit.Check("public static class Code { public static int Answer() { while (true) { } } }")).Steps[0];
        Assert.That(step.Expected, Is.EqualTo("an answer within 2 seconds"));
        Assert.That(clock.Elapsed.TotalSeconds, Is.LessThan(20));
    }

    [TestCase("for (var i = 0; ; i++) System.Console.WriteLine(new string('x', 1000));", TestName = "Endless_output_is_stopped_and_cut")]
    public async Task Endless_output(string body)
    {
        using var kit = new TestKit(Good, AnswerCheck, [TestKit.Step(seconds: 2)]);
        var step = (await kit.Check($"public static class Code {{ public static int Answer() {{ {body} }} }}")).Steps[0];
        Assert.That(step.Status, Is.EqualTo(StepStatus.Missed));
        Assert.That(step.Output!.Length, Is.LessThanOrEqualTo(20_000));
    }

    [TestCase("return Answer() + 1;", "Stack overflow", TestName = "A_stack_overflow_is_explained")]
    [TestCase("System.Environment.Exit(0); return 1;", "ended early", TestName = "Leaving_the_process_does_not_count_as_passed")]
    public async Task A_process_that_ends_early_fails(string body, string says)
    {
        using var kit = new TestKit(Good, AnswerCheck);
        var step = (await kit.Check($"public static class Code {{ public static int Answer() {{ {body} }} }}")).Steps[0];
        Assert.That(step.Status, Is.EqualTo(StepStatus.Missed));
        Assert.That(step.Actual, Does.Contain(says));
    }

    // The learner's code starts a process that would live for a minute, and writes its number to a file.
    private const string Starts = """
        public static class Code
        {
            public static int Answer()
            {
                var start = new System.Diagnostics.ProcessStartInfo(OperatingSystem.IsWindows() ? "ping" : "sleep") { UseShellExecute = false };
                foreach (var a in OperatingSystem.IsWindows() ? new[] { "-n", "60", "127.0.0.1" } : new[] { "60" }) start.ArgumentList.Add(a);
                var child = System.Diagnostics.Process.Start(start)!;
                File.WriteAllText(Path.Combine(Environment.GetEnvironmentVariable("LAB_WORK")!, "child.txt"), child.Id.ToString());
                WAIT
                return 42;
            }
        }
        """;

    [TestCase("", StepStatus.Passed, TestName = "A_child_process_is_stopped_after_a_step_that_passes")]
    [TestCase("Thread.Sleep(60000);", StepStatus.Missed, TestName = "A_child_process_is_stopped_at_the_time_limit")]
    public async Task Child_processes_are_stopped(string wait, StepStatus expected)
    {
        using var kit = new TestKit(Good, AnswerCheck, [TestKit.Step(seconds: 6)]);
        var clock = Stopwatch.StartNew();
        var step = (await kit.Check(Starts.Replace("WAIT", wait))).Steps[0];
        Assert.That(step.Status, Is.EqualTo(expected), step.Actual);
        Assert.That(clock.Elapsed.TotalSeconds, Is.LessThan(40));
        var child = int.Parse(File.ReadAllText(Path.Combine(kit.Work, "child.txt")));
        Assert.That(() => Alive(child), Is.False.After(5000, 100));
    }

    private static bool Alive(int id)
    {
        try { using var process = Process.GetProcessById(id); return !process.HasExited && process.ProcessName is "ping" or "PING" or "sleep"; }
        catch (ArgumentException) { return false; }
        catch (InvalidOperationException) { return false; }
    }

    [Test]
    public async Task A_skipped_step_is_never_counted_as_passed()
    {
        var check = """
            using Labs.Checks;
            public static class Step1 { public static void Run() => Check.Skip("Docker is not running."); }
            public static class Step2 { public static void Run() { } }
            """;
        using var kit = new TestKit(Good, check, [TestKit.Step("one"), TestKit.Step("two")]);
        var result = await kit.Check(Good);
        Assert.That(result.Steps.Select(s => s.Status), Is.EqualTo(new[] { StepStatus.Skipped, StepStatus.Passed }));
        Assert.That(result.Steps[0].Actual, Is.EqualTo("Docker is not running."));
        Assert.That((result.Passed, result.Skipped, result.Done), Is.EqualTo((1, 1, false)));
        var (code, text) = await kit.Command("check", "small");
        Assert.That(code, Is.Zero);
        Assert.That(text, Does.Contain("skip 1. one").And.Contain("Docker is not running.").And.Contain("1 of 2 steps done, 1 skipped and not counted as done"));
        Assert.That(text, Does.Not.Contain("Lab done"));
    }

    [Test]
    public async Task Tests_of_the_learner_must_pass_first_and_then_catch_every_broken_version()
    {
        var tests = new TestsCheck(["Code.cs"], "Subject.cs", [new("a + b", "a - b", "It does not add."), new("a + b", "a + b + (a == 0 ? 1 : 0)", "Zero matters.")]);
        using var kit = new TestKit("// tests", AnswerCheck, [TestKit.Step(tests: tests)]);
        File.WriteAllText(Path.Combine(kit.Lab.SolutionFolder, "Subject.cs"), "public static class Subject { public static int Add(int a, int b) => a + b; }");
        new Workspace(kit.Kit).Start(kit.Lab);
        static string Tests(params string[] bodies) => "using NUnit.Framework; public class T { " + string.Concat(bodies.Select((b, i) => $"[Test] public void T{i}() => Assert.That({b}); ")) + "}";

        var none = (await kit.Check("public class T { }")).Steps[0];
        Assert.That(none.Status, Is.EqualTo(StepStatus.Todo), none.Actual);
        var wrong = (await kit.Check(Tests("Subject.Add(1, 2) == 4"))).Steps[0];
        Assert.That(wrong.Expected, Is.EqualTo("your tests pass against the correct Subject.cs"));
        var weak = (await kit.Check(Tests("Subject.Add(1, 2) == 3"))).Steps[0];
        Assert.That(weak.Expected, Is.EqualTo("your tests fail against broken version 2 of 2"));
        Assert.That(weak.Actual, Does.Contain("Zero matters."));
        var strong = (await kit.Check(Tests("Subject.Add(1, 2) == 3", "Subject.Add(0, 0) == 0"))).Steps[0];
        Assert.That(strong.Status, Is.EqualTo(StepStatus.Passed), strong.Actual);
    }

    [TestCase("missing", "CS0103")]
    [TestCase("Stop()", "ended early")]
    public async Task A_broken_build_or_crash_is_not_a_detected_fault(string change, string clue)
    {
        var tests = new TestsCheck(["Code.cs"], "Subject.cs", [new("=> 3", "=> " + change, "wrong sum")]);
        using var kit = new TestKit("// tests", AnswerCheck, [TestKit.Step(tests: tests)]);
        File.WriteAllText(Path.Combine(kit.Lab.SolutionFolder, "Subject.cs"),
            "public static class Subject { public static int Add() => 3; static int Stop() { Environment.Exit(7); return 0; } }");
        new Workspace(kit.Kit).Start(kit.Lab);
        var result = await kit.Check("using NUnit.Framework; public class T { [Test] public void Adds() => Assert.That(Subject.Add() == 3); }");
        Assert.That(result.Done, Is.False);
        Assert.That(result.Steps[0].Actual, Does.Contain(clue));
    }

    [Test]
    public async Task Tests_of_the_learner_may_be_written_for_xunit_too()
    {
        using var kit = new TestKit("// tests", AnswerCheck, [TestKit.Step(tests: new(["Code.cs"], "Subject.cs", [new("a + b", "a - b", "It does not add.")]))]);
        File.WriteAllText(Path.Combine(kit.Lab.SolutionFolder, "Subject.cs"), "public static class Subject { public static int Add(int a, int b) => a + b; }");
        new Workspace(kit.Kit).Start(kit.Lab);
        static string Fact(string body) => $"public class T {{ [Xunit.Fact] public void Adds() => {body}; }}";

        Assert.That((await kit.Check(Fact("Xunit.Assert.Equal(0, Subject.Add(0, 0))"))).Steps[0].Actual, Does.Contain("It does not add."));
        var strong = (await kit.Check(Fact("Xunit.Assert.Equal(3, Subject.Add(1, 2))"))).Steps[0];
        Assert.That(strong.Status, Is.EqualTo(StepStatus.Passed), strong.Actual);
    }

    [Test]
    public void A_temporary_folder_disappears_with_its_read_only_files()
    {
        string path;
        using (var folder = new ScratchFolder())
        {
            path = folder.Path;
            var file = Path.Combine(folder.Sub("objects"), "a");
            File.WriteAllText(file, "x");
            File.SetAttributes(file, FileAttributes.ReadOnly);
        }
        Assert.That(Directory.Exists(path), Is.False);
    }

    [Test]
    public void Every_sentence_about_a_compiler_error_is_short_and_ends_with_a_full_stop()
    {
        foreach (var id in CompileHelp.Known)
            Assert.That(CompileHelp.For(id), Does.Match(@"^\S.{20,140}\.$"), id);
        string[] added = ["CS0023", "CS0070", "CS0136", "CS0182", "CS0201", "CS0411", "CS1929", "CS1998", "CS4014", "CS8600", "CS8602", "CS8820"];
        Assert.That(CompileHelp.Known, Is.SupersetOf(added));
        foreach (var id in added)
            Assert.That(CompileHelp.For(id), Is.Not.EqualTo(CompileHelp.For("CS9999")), id);
    }
}
