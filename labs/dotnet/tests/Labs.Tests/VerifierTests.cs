using Labs.Engine;
using NUnit.Framework;

namespace Labs.Tests;

/// <summary>"verify" protects the labs, so it must notice each way in which a lab can be wrong.</summary>
public class VerifierTests
{
    private const string Solution = """
        public static class Code
        {
            public static int Answer()
            {
                // lab:begin Step 1
                return 42;
                // lab:end
            }
        }
        """;

    private static async Task<IReadOnlyList<string>> Problems(string solution, string expected, params PlantedMistake[] mistakes)
    {
        var check = $$"""
            using Labs.Checks;
            public static class Step1 { public static void Run() => {{expected}}; }
            """;
        using var kit = new TestKit(solution, check, mistakes: mistakes);
        return (await new LabVerifier(new LabChecker(kit.Kit)).Verify(kit.Lab)).Problems;
    }

    private const string Right = "Check.Equal(42, Code.Answer(), \"the answer\", \"Answer\")";

    [Test]
    public async Task A_solution_that_fails_is_reported() =>
        Assert.That(await Problems(Solution, Right.Replace("42", "43")), Has.Some.Contains("the solution does not pass step 1"));

    [Test]
    public async Task A_starter_that_passes_is_reported() =>
        Assert.That(await Problems(Solution, "_ = 1"), Has.Some.EqualTo("the starter already passes step 1"));

    [Test]
    public async Task A_mistake_that_escapes_is_reported() =>
        Assert.That(await Problems(Solution, Right, new PlantedMistake(1, "Code.cs", "return 42;", "return 40 + 2;", "x")), Has.Some.Contains("step 1 passes although"));

    [Test]
    public async Task A_mistake_with_another_message_is_reported() =>
        Assert.That(await Problems(Solution, Right, new PlantedMistake(1, "Code.cs", "return 42;", "return 1;", "two")), Has.Some.Contains("should say \"two\""));

    [Test]
    public async Task A_mistake_that_no_longer_fits_the_solution_is_reported() =>
        Assert.That(await Problems(Solution, Right, new PlantedMistake(1, "Code.cs", "return 7;", "return 1;", "x")), Has.Some.Contains("must occur exactly once"));

    [Test]
    public async Task A_skip_while_checking_a_mistake_keeps_verification_incomplete()
    {
        const string check = """
            using Labs.Checks;
            public static class Step1
            {
                public static void Run()
                {
                    if (Code.Answer() == 1) Check.Skip("Service unavailable");
                    Check.Equal(42, Code.Answer(), "the answer", "Answer");
                }
            }
            """;
        using var kit = new TestKit(Solution, check, mistakes: [new(1, "Code.cs", "return 42;", "return 1;", "answer")]);
        var result = await new LabVerifier(new LabChecker(kit.Kit)).Verify(kit.Lab);
        Assert.That(result.Skipped, Has.Some.Contains("mistake 1").And.Contains("Service unavailable"));
    }

    [Test]
    public async Task The_course_checker_runs_each_walk_case_the_annotated_example_and_a_declaration()
    {
        using var kit = new TestKit(Solution, "");
        using var folder = new ScratchFolder();
        var pack = Path.Combine(folder.Path, "pack.json");
        var evidence = Path.Combine(folder.Path, "evidence.json");
        await File.WriteAllTextAsync(pack, """
            {"questions": [], "lessons": [{"id":"results","blocks":[
              {"kind":"walk","walk":{"code":{"source":"System.Console.WriteLine(1);"},"cases":[
                {"title":"original","steps":[{"output":"1"}]},
                {"title":"changed","source":"System.Console.WriteLine(2);","steps":[{"output":"1"}]}
              ]}},
              {"kind":"beside","title":"annotated","beside":{"code":{"source":"System.Console.WriteLine(3);"}}},
              {"kind":"code","title":"library","text":"public class Report\n{ public static int Count => 4;\n}"}
            ]}]}
            """);
        await File.WriteAllTextAsync(evidence, """
            {"results/annotated":{"prints":"3"},
             "results/library":{"probe":"System.Console.WriteLine(Report.Count);","prints":"5"}}
            """);
        var result = await new CourseVerifier(kit.Kit).Verify(pack, evidence);
        Assert.That((result.Checked, result.Fragments), Is.EqualTo((4, 0)));
        Assert.That(result.Problems, Has.Count.EqualTo(2));
        Assert.That(result.Problems, Has.Some.Contains("changed: prints\n2\ninstead of\n1"));
        Assert.That(result.Problems, Has.Some.Contains("library: prints\n4\ninstead of\n5"));
    }
}
