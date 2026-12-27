using System.Text.Json.Nodes;
using LearnForge.Core;
using Xunit;

namespace LearnForge.Tests;

public class ActivityTests
{
    private static readonly Pack Sampler = TestApi.LoadPack("activity-sampler");
    private static Question Get(string id) => Sampler.Questions.Single(q => q.Id == id);
    private static Answer Cases(params (string Input, string Expected)[] cases) => new([], [], Cases: cases.Select(c => new TestCase(c.Input, c.Expected)).ToArray());
    private static Answer Strokes(params StrokePoint[][] strokes) => new([], [], Strokes: strokes);
    private static StrokePoint[] Line(int x1, int y1, int x2, int y2) => [new(x1, y1), new(x2, y2)];
    private static string[] Errors(Pack pack) => ContentEngine.Validate(pack).Select(d => d.Message).ToArray();
    private static Pack With(Question changed) => Sampler with { Questions = Sampler.Questions.Select(q => q.Id == changed.Id ? changed : q).ToArray() };
    private static Pack WithBlock(ContentBlock block) => Sampler with { Lessons = [Sampler.Lessons[0] with { Blocks = [.. Sampler.Lessons[0].Blocks, block] }, .. Sampler.Lessons[1..]] };

    [Fact] public void Boundary_cases_catch_every_planted_fault()
    {
        var grade = Grader.Score(Get("age-lab"), Cases(("17", "Refused"), ("18", "Accepted"), ("65", "Accepted"), ("66", "Refused")));
        Assert.True(grade.FullyCorrect);
        Assert.Equal(4, grade.Details!.Length);
        Assert.Equal(["17 → Refused", "18 → Accepted", "65 → Accepted", "66 → Refused"], grade.Correct.Order());
    }

    [Fact] public void Middle_and_wrong_cases_earn_no_credit()
    {
        var middle = Grader.Score(Get("age-lab"), Cases(("40", "Accepted"), ("18", "Accepted")));
        Assert.Equal((0.25m, false), (middle.Earned, middle.FullyCorrect));
        Assert.Contains(middle.Details!, d => !d.Right && d.Feedback.Contains("too old"));
        // A wrong expectation catches nothing, even where a fault lives, and costs the full mark.
        var wrong = Grader.Score(Get("age-lab"), Cases(("17", "Accepted"), ("18", "Accepted"), ("65", "Accepted"), ("66", "Refused")));
        Assert.Equal((0.6m, false), (wrong.Earned, wrong.FullyCorrect));
        Assert.Equal(0, Grader.Score(Get("age-lab"), null).Earned);
    }

    [Fact] public void Labs_refuse_unknown_repeated_and_too_many_cases()
    {
        var lab = Get("parcel-lab");
        Assert.NotNull(Grader.Validate(lab, Cases(("4", "Medium"))));
        Assert.NotNull(Grader.Validate(lab, Cases(("2", "Huge"))));
        Assert.NotNull(Grader.Validate(lab, Cases(("2", "Small"), ("2", "Medium"))));
        Assert.NotNull(Grader.Validate(lab, Cases([.. lab.Lab!.Rows.Take(6).Select(r => (r.Input, r.Outcome))])));
        Assert.NotNull(Grader.Validate(Get("pick-the-pair"), Cases(("2", "Small"))));
        Assert.NotNull(Grader.Validate(lab, new Answer([], [], "text")));
    }

    [Fact] public void A_lab_must_be_solvable_and_its_faults_must_differ_from_the_rule()
    {
        var lab = Get("age-lab");
        Assert.Contains("maxCases is too low to catch every fault.", Errors(With(lab with { Lab = lab.Lab! with { MaxCases = 3 } })));
        var harmless = lab.Lab!.Faults[0] with { Outcomes = new() { ["18"] = "Accepted" } };
        Assert.Contains(Errors(With(lab with { Lab = lab.Lab with { Faults = [harmless] } })), e => e.Contains("inputs it gets wrong"));
        Assert.Contains(Errors(With(lab with { Lab = null })), e => e.Contains("needs its lab contents"));
        Assert.Contains(Errors(With(Get("pick-the-pair") with { Lab = lab.Lab })), e => e.Contains("Only case lab questions"));
    }

    [Fact] public void Strokes_are_judged_on_order_direction_and_position()
    {
        var ten = Get("write-ten");
        StrokePoint[] across = Line(180, 500, 830, 470), down = Line(510, 150, 490, 860);
        Assert.True(Grader.Score(ten, Strokes(across, down)).FullyCorrect);
        string[] Feedback(params StrokePoint[][] strokes) => Grader.Score(ten, Strokes(strokes)).Details!.Select(d => d.Feedback.Split(':', '.')[0]).ToArray();
        Assert.Equal(["Order", "Order"], Feedback(down, across));
        Assert.Equal(["Direction", "Order, direction and position are right"], Feedback(across.Reverse().ToArray(), down));
        Assert.Equal(["Position", "Order, direction and position are right"], Feedback(Line(150, 900, 850, 900), down));
        Assert.Equal(["Order, direction and position are right", "This stroke is missing"], Feedback(across));
        Assert.Equal(3, Feedback(across, down, down).Length);
        Assert.False(Grader.Score(ten, Strokes(across, down, down)).FullyCorrect);
    }

    [Fact] public void Drawing_speed_and_point_count_do_not_matter()
    {
        var slowStart = Enumerable.Range(0, 60).Select(i => new StrokePoint(150 + i, 480)).Append(new(850, 480)).ToArray();
        Assert.True(Grader.Score(Get("write-ten"), Strokes(slowStart, Line(500, 130, 500, 880))).FullyCorrect);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(201)]
    public void Strokes_have_size_limits(int points) =>
        Assert.NotNull(Grader.Validate(Get("write-ten"), Strokes(Enumerable.Repeat(new StrokePoint(1, 1), points).ToArray())));

    [Fact] public void Strokes_must_stay_inside_the_square() =>
        Assert.NotNull(Grader.Validate(Get("write-ten"), Strokes(Line(0, 0, 1001, 5))));

    [Fact] public void Writing_content_is_checked()
    {
        var ten = Get("write-ten");
        Assert.Contains(Errors(With(ten with { Writing = ten.Writing! with { Character = "十人" } })), e => e.Contains("exactly one character"));
        Assert.Contains(Errors(With(ten with { Writing = ten.Writing with { Language = "xx" } })), e => e.Contains("Unsupported writing language"));
        Assert.Contains(Errors(With(ten with { Writing = ten.Writing with { Strokes = [] } })), e => e.Contains("at least one stroke"));
    }

    [Fact] public void Delivery_carries_no_keys()
    {
        var lab = Json.Write(DeliveryQuestion.From(Get("age-lab")));
        foreach (var secret in new[] { "faults\"", "rows", "lower-exclusive", "too young" }) Assert.DoesNotContain(secret, lab);
        var writing = Json.Write(DeliveryQuestion.From(Get("write-person")));
        Assert.DoesNotContain("人", writing); Assert.DoesNotContain("\\u4EBA", writing); Assert.DoesNotContain("strokes", writing);
        Assert.Equal("十", DeliveryQuestion.From(Get("write-ten")).Writing!.Character);
    }

    [Fact] public void Lesson_blocks_must_resolve()
    {
        Assert.Empty(Errors(Sampler));
        Assert.Contains(Errors(WithBlock(new(ContentBlockKind.Question, "", QuestionId: "nowhere"))), e => e.Contains("questionId of a question"));
        Assert.Contains(Errors(WithBlock(new(ContentBlockKind.Recall, "", CardId: "testing/nowhere/forward"))), e => e.Contains("cardId of a flashcard"));
        Assert.Contains(Errors(WithBlock(new(ContentBlockKind.Text, "Text", QuestionId: "write-big"))), e => e.Contains("Only question blocks"));
        Assert.Contains(Errors(WithBlock(new(ContentBlockKind.Question, "", QuestionId: "age-lab"))), e => e.Contains("each once"));
        Assert.Contains(Errors(With(Get("write-big") with { FamilyId = "write-ten" })), e => e.Contains("cannot share its family"));
        var paper = Sampler.Blueprints[0] with { Id = "paper", QuestionIds = ["parcel-lab", "write-big", "write-ten"] };
        Assert.Contains(Errors(Sampler with { Blueprints = [paper] }), e => e.Contains("a lesson shows"));
    }

    [Fact] public void Composed_sessions_leave_lesson_questions_out()
    {
        for (var seed = 0; seed < 20; seed++)
            Assert.DoesNotContain(ExamComposer.Compose(Sampler, Sampler.Blueprints[0], [], seed.ToString()), q => Sampler.LessonQuestions().Contains(q.Id));
    }

    [Fact] public void A_completion_course_with_only_lesson_questions_needs_no_session()
    {
        var lessonOnly = Sampler with { Questions = Sampler.Questions.Where(q => Sampler.LessonQuestions().Contains(q.Id)).ToArray(), Blueprints = [] };
        Assert.Empty(Errors(lessonOnly));
        Assert.Contains(Errors(lessonOnly with { Goal = CourseGoal.Mastery }), e => e.Contains("session blueprint"));
    }

    [Fact] public void Answers_without_the_new_fields_serialize_as_before()
    {
        Assert.Equal(["selected", "slots", "text"], JsonNode.Parse(Json.Write(new Answer(["a"], [])))!.AsObject().Select(p => p.Key));
        Assert.Null(Json.Read<Answer>("""{"selected":["a"],"slots":{},"text":null}""").Confidence);
        var pack = Json.Write(TestApi.LoadPack("reasoning-foundations"));
        foreach (var name in new[] { "questionId", "cardId", "lab", "writing" }) Assert.DoesNotContain($"\"{name}\"", pack);
    }

    [Fact] public void Confidence_is_reported_against_correctness()
    {
        Grade Marked(bool right) => new(right ? 1 : 0, 1, right, [], null, "");
        Answer Said(Confidence? c, bool answered = true) => new(answered ? ["a"] : [], [], Confidence: c);
        var bands = ConfidenceReport.Build(
            new Dictionary<string, Answer> { ["1"] = Said(Confidence.Certain), ["2"] = Said(Confidence.Certain), ["3"] = Said(Confidence.Guessing), ["4"] = Said(null), ["5"] = Said(Confidence.Guessing, false) },
            new Dictionary<string, Grade> { ["1"] = Marked(true), ["2"] = Marked(false), ["3"] = Marked(true), ["4"] = Marked(true), ["5"] = Marked(false) });
        Assert.Equal([new(Confidence.Certain, 2, 1), new(Confidence.Guessing, 1, 1)], bands!);
        Assert.Null(ConfidenceReport.Build(new Dictionary<string, Answer> { ["1"] = Said(null) }, new Dictionary<string, Grade> { ["1"] = Marked(true) }));
    }

    [Fact] public void The_compact_exam_format_carries_labs_and_writing()
    {
        var source = JsonNode.Parse(ExamSourceTests.SampleSource())!.AsObject();
        var domain = source["domains"]![0]!["id"]!.GetValue<string>();
        foreach (var (kind, field, id) in new[] { ("caseLab", "lab", "age-lab"), ("writing", "writing", "write-ten") })
            source["questions"]!.AsArray().Add(new JsonObject
            {
                ["id"] = "extra-" + id, ["kind"] = kind, ["prompt"] = "Try this.", ["explanation"] = "Because.", ["domain"] = domain,
                [field] = JsonNode.Parse(Json.Write(field == "lab" ? (object)Get(id).Lab! : Get(id).Writing!))
            });
        var result = ContentEngine.Compile(source.ToJsonString());
        Assert.True(result.Success, string.Join("\n", result.Diagnostics.Select(d => d.Message)));
        Assert.NotNull(result.Pack!.Questions.Single(q => q.Id == "extra-age-lab").Lab);
    }
}
