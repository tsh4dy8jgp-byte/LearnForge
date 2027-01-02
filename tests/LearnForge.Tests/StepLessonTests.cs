using Xunit;

namespace LearnForge.Tests;

// The step-by-step blocks: an explanation joined to the line, message or sentence it explains.
public class StepLessonTests
{
    private static readonly CodeSample Program = new("python", "a = 1\nb = a + 1\nprint(b)");
    private static readonly WalkStep[] Steps = [new(1, 0, "Start", "a is 1."), new(3, 1, "Print", "It prints b.", Skipped: [2], Values: [new("b", "2", true)], Output: "2")];
    private static readonly LessonWalk Walk = new(Program, ["Set up", "Print"], [new("Normal", Steps)]);
    private static readonly LessonFlow Flow = new(["Person", "Agent"], ["Ask"], [new("Yes", [new(0, 1, "hello", 0, "Ask", "They ask."), new(1, 1, "thinks", 0, "Think", "It thinks.")])]);
    private static readonly LineOrder Order = new(new() { ["one"] = new("One is first", "Nothing can come before it.") }, "def count():");

    private static ContentBlock Block(LessonWalk walk) => new(ContentBlockKind.Walk, "", "Run it", Walk: walk);
    private static ContentBlock Block(LessonFlow flow) => new(ContentBlockKind.Flow, "", "Who does what", Flow: flow);
    private static Question Sequence(LineOrder? order) => new("lines", "lines", QuestionKind.Sequence, "Put the lines in order.", ["o"],
        [new("one", "one"), new("two", "two"), new("three", "three")], [], 0, false, new Grading(ScoringPolicy.Exact, ["one", "two", "three"]), "One, two, three.", Order: order);
    private static string[] Errors(ContentBlock block, params Question[] questions)
    {
        var demo = CoreTests.Demo();
        var lesson = demo.Lessons[0] with { Blocks = [.. demo.Lessons[0].Blocks, block] };
        return ContentEngine.Validate(demo with
        {
            Lessons = [lesson, .. demo.Lessons.Skip(1)],
            Questions = [.. demo.Questions, .. questions.Select(q => q with { ObjectiveIds = [demo.Objectives[0].Id] })]
        }).Select(d => d.Message).ToArray();
    }

    [Fact] public void Complete_blocks_are_valid()
    {
        Assert.Empty(Errors(Block(Walk)));
        Assert.Empty(Errors(Block(Flow)));
        Assert.Empty(Errors(new(ContentBlockKind.Key, "Ask first.", "The short version")));
        Assert.Empty(Errors(new(ContentBlockKind.Beside, "", Beside: new(Program, [new(1, "One."), new(2, "Two.", Key: true)]))));
        Assert.Empty(Errors(new(ContentBlockKind.Stages, "", "Three points", [["Where", "What"], ["In", "Read"], ["Out", "Check"]])));
        Assert.Empty(Errors(new(ContentBlockKind.Timeline, "", "A run", Timeline: new([new("Model", 0, 1.5m)], [new("What is slow?", [0], "The model.")]))));
        Assert.Empty(Errors(new(ContentBlockKind.Levels, "", Levels: new("Limit", [new("Low", [new("Mild", "Blocked", true)]), new("High", [new("Mild", "Passes", false)])]))));
        Assert.Empty(Errors(new(ContentBlockKind.Code, "x = 1", Plain: new("Sets x.", [new("Model", 50)]))));
    }

    [Fact] public void Steps_point_at_lines_parts_and_actors_that_exist()
    {
        LessonWalk With(params WalkStep[] steps) => Walk with { Cases = [new("Normal", steps)] };
        Assert.Contains(Errors(Block(With(Steps[0], Steps[1] with { Line = 4 }))), e => e.Contains("line that the program does not have"));
        Assert.Contains(Errors(Block(With(Steps[0], Steps[1] with { Skipped = [3] }))), e => e.Contains("line that the program does not have"));
        Assert.Contains("Steps go through the parts in order.", Errors(Block(With(Steps[1], Steps[0]))));
        Assert.Contains("A case has 2–60 steps.", Errors(Block(With(Steps[0]))));
        Assert.Contains("Use 1–6 cases with distinct titles.", Errors(Block(Walk with { Cases = [Walk.Cases[0], Walk.Cases[0]] })));
        Assert.Contains(Errors(Block(Flow with { Actors = ["Person", "Person"] })), e => e.Contains("distinct actors"));
        Assert.Contains(Errors(Block(Flow with { Cases = [new("Yes", [Flow.Cases[0].Steps[0] with { To = 2 }, Flow.Cases[0].Steps[1]])] })), e => e.Contains("unknown actor"));
    }

    [Fact] public void Each_kind_carries_its_own_contents_only()
    {
        Assert.Contains(Errors(new(ContentBlockKind.Walk, "", "Run it")), e => e.Contains("has walk contents"));
        Assert.Contains(Errors(new(ContentBlockKind.Text, "Hello", Flow: Flow)), e => e.Contains("has flow contents"));
        Assert.Contains("Only code blocks have a plain view.", Errors(new(ContentBlockKind.Text, "Hello", Plain: new("Hi"))));
        Assert.Contains(Errors(new(ContentBlockKind.Beside, "", Beside: new(Program, [new(2, "One.")]))), e => e.Contains("cover 2 lines, but the program has 3"));
    }

    [Fact] public void A_prediction_is_a_plain_choice_that_stays_out_of_sessions()
    {
        var guess = new Question("guess", "guess", QuestionKind.Single, "Which line runs next?", ["o"], [new("a", "Two"), new("b", "Three")], [], 1, false, new Grading(ScoringPolicy.Exact, ["b"]), "Line two is skipped.");
        var asking = Block(Walk with { Cases = [new("Normal", [Steps[0], Steps[1] with { QuestionId = "guess" }]), new("Again", [Steps[0], Steps[1] with { QuestionId = "guess" }])] });
        Assert.Empty(Errors(asking, guess));
        Assert.Contains(Errors(asking), e => e.Contains("single-choice question of this pack"));
        Assert.Contains(Errors(asking, Sequence(null) with { Id = "guess" }), e => e.Contains("single-choice question of this pack"));

        var demo = CoreTests.Demo();
        var pack = demo with { Lessons = [demo.Lessons[0] with { Blocks = [asking] }], Questions = [.. demo.Questions, guess with { ObjectiveIds = [demo.Objectives[0].Id] }] };
        Assert.Equal(["guess"], pack.Predictions());
        Assert.Contains("guess", pack.LessonQuestions());
        Assert.DoesNotContain(ContentLinter.Lint(pack), d => d.Path == "guess" && d.Code == "LF209");
    }

    [Fact] public void Ordered_lines_are_judged_up_to_the_first_mistake()
    {
        var question = Sequence(Order);
        var grade = Grader.Score(question, new Answer(["two", "one", "three"], []));
        Assert.Equal([new GradeDetail("One is first", false, "Nothing can come before it.")], grade.Details!);
        // The third line is right by chance and is not judged. A line without a hint of its own gets a neutral one.
        Assert.Equal(["one", "Not this line yet"], Grader.Score(question, new Answer(["one", "three", "two"], [])).Details!.Select(d => d.Title));
        Assert.All(Grader.Score(question, new Answer(["one", "two", "three"], [])).Details!, d => Assert.True(d.Right));
        Assert.Null(Grader.Score(Sequence(null), new Answer(["two", "one", "three"], [])).Details);
    }

    [Fact] public void Mistake_hints_never_reach_delivery()
    {
        var delivered = Json.Write(DeliveryQuestion.From(Sequence(Order)));
        Assert.Contains("def count():", delivered);
        Assert.DoesNotContain("One is first", delivered);
        Assert.DoesNotContain("mistakes", delivered);
        Assert.Contains(Errors(new(ContentBlockKind.Text, "Hello"), Sequence(Order with { Mistakes = new() { ["four"] = new("No", "No") } })), e => e.Contains("known options"));
    }

    [Fact] public void Packs_without_steps_serialize_as_before()
    {
        var json = Json.Write(TestApi.LoadPack("activity-sampler"));
        foreach (var field in new[] { "walk", "flow", "beside", "timeline", "levels", "plain", "role", "order" }) Assert.DoesNotContain($"\"{field}\":", json);
    }
}
