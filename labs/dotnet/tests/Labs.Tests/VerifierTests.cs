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
}
