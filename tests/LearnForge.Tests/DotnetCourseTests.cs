using LearnForge.Core;
using Xunit;

namespace LearnForge.Tests;

/// <summary>Promises of the .NET test automation course that neither the compiler nor the linter checks.</summary>
public class DotnetCourseTests
{
    private static readonly Pack Course = TestApi.LoadPack("dotnet-test-automation");
    private static readonly CourseDesign Design = DesignEngine.Compile(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "packs", "dotnet-test-automation.design.json"))).Design!;
    private static readonly string[] Refreshers = ["csharp-language", "objects-and-collections", "test-runner-basics", "api-testing-basics"];
    private static readonly IReadOnlySet<string> CrossChecks = Course.CrossCheckObjectives();
    private static readonly string[] WeekOne = ["types-and-memory", "generics-and-linq", "errors-files-config"];
    private static IEnumerable<Question> SessionQuestions => Course.Questions.Where(q => !Course.LessonQuestions().Contains(q.Id));

    [Fact]
    public void All_planned_stops_are_open_with_four_cross_checks_and_three_checkpoints()
    {
        Assert.Empty(ContentEngine.Validate(Course));
        Assert.Empty(ContentLinter.Lint(Course));
        Assert.Empty(Course.PlannedStops());
        Assert.Equal(52, Course.AvailableObjectives().Length);
        Assert.Equal(4, CrossChecks.Count);
        Assert.Equal(3, Course.Blueprints.Count(b => b.Id.StartsWith("checkpoint-", StringComparison.Ordinal)));
    }

    [Fact]
    public void Design_compiles_with_dark_palette_and_step_lessons()
    {
        Assert.Empty(DesignEngine.Validate(Design));
        Assert.Empty(DesignEngine.ValidateFor(Design, Course));
        Assert.NotNull(Design.Palette.Dark);
        Assert.Equal(DesignLessons.Steps, Design.Lessons);
    }

    [Theory]
    [InlineData("first")]
    [InlineData("second")]
    public void The_diagnostic_has_five_questions_for_each_refresher_and_ten_for_week_one(string seed)
    {
        var questions = ExamComposer.Compose(Course, Course.Blueprints.Single(b => b.Id == "diagnostic"), [], seed);

        Assert.Equal(30, questions.Select(q => q.FamilyId).Distinct().Count());
        Assert.All(questions, q => Assert.Equal("diagnostic", q.ObjectiveIds[1]));
        Assert.All(Refreshers, id => Assert.Equal(5, questions.Count(q => q.ObjectiveIds[0] == id)));
        Assert.Equal(10, questions.Count(q => WeekOne.Contains(q.ObjectiveIds[0])));
    }

    [Fact]
    public void Easy_answers_never_count_towards_a_senior_stop()
    {
        Assert.All(Course.Questions.Where(q => q.ObjectiveIds.Intersect(Refreshers).Any()), q => Assert.Empty(q.ObjectiveIds.Except([.. Refreshers, "diagnostic"])));
        Assert.All(Course.Objectives.Where(o => !Refreshers.Contains(o.Id)), o => Assert.Empty(o.Prerequisites.Intersect(Refreshers)));
    }

    public static TheoryData<string> Checkpoints => new(Course.Blueprints.Select(b => b.Id).Where(id => id.StartsWith("checkpoint-", StringComparison.Ordinal)));

    [Theory]
    [MemberData(nameof(Checkpoints))]
    public void A_checkpoint_is_a_fixed_paper_mostly_about_code_with_a_fifth_of_easier_questions(string id)
    {
        var paper = Course.Blueprints.Single(b => b.Id == id);
        var questions = paper.QuestionIds!.Select(q => Course.Questions.Single(c => c.Id == q)).ToArray();

        Assert.Equal((30, 30, 50, 22.5m), (paper.Count, questions.Length, paper.Minutes, paper.PassPoints));
        Assert.Equal(6, questions.Count(q => Refreshers.Contains(q.ObjectiveIds[0])));
        Assert.InRange(questions.Count(q => q.Code is not null), 15, 30);
        Assert.InRange(questions.Select(q => q.Kind).Distinct().Count(), 5, 99);
        Assert.Empty(Course.LessonQuestions().Intersect(paper.QuestionIds!));
    }

    [Fact]
    public void Checkpoint_two_devotes_twenty_questions_to_runners_and_apis()
    {
        string[] topics = ["test-runner-basics", "nunit-in-depth", "extending-nunit", "custom-assertions",
            "xunit-migration", "parallel-runs", "api-testing-basics", "rest-files", "graphql", "resilience", "wiremock", "pact"];
        var ids = Course.Blueprints.Single(b => b.Id == "checkpoint-2").QuestionIds!;
        Assert.Equal(20, Course.Questions.Count(q => ids.Contains(q.Id) && topics.Contains(q.ObjectiveIds[0])));
    }

    [Fact]
    public void Practice_never_shows_a_question_of_a_checkpoint()
    {
        Assert.True(Course.ReserveFixedPapers);
        var reserved = Course.Blueprints.Where(b => b.QuestionIds is { Length: > 0 }).SelectMany(b => b.QuestionIds!).ToHashSet();
        Assert.NotEmpty(reserved);
        foreach (var practice in Course.Blueprints.Where(b => b.QuestionIds is not { Length: > 0 }))
            Assert.DoesNotContain(ExamComposer.Compose(Course, practice, [], "any"), q => reserved.Contains(q.Id));
    }

    [Fact]
    public void Every_senior_stop_asks_for_a_result_together_with_its_reason()
    {
        Assert.All(Course.AvailableObjectives().Where(o => o.Id != "diagnostic" && !CrossChecks.Contains(o.Id) && !Refreshers.Contains(o.Id)), stop =>
        {
            var question = SessionQuestions.Single(q => q.Id == stop.Id + "-result-and-reason");
            Assert.Equal((QuestionKind.Dropdown, 2), (question.Kind, question.Slots.Length));
            var cards = Course.Decks.SelectMany(d => d.Notes).Where(n => n.ObjectiveIds.Contains(stop.Id) && n.Tags?.Contains("defend-it") == true);
            Assert.All(cards, card => Assert.Matches("^Answer: .+\nBecause: .+\nTrade-off: .+$", card.Back));
        });
    }

    [Fact]
    public void Every_stop_has_enough_practice_and_cards()
    {
        Assert.All(Course.AvailableObjectives().Where(o => o.Id != "diagnostic" && !CrossChecks.Contains(o.Id)), stop =>
        {
            var reserved = Course.Blueprints.SelectMany(b => b.QuestionIds ?? []).ToHashSet();
            var pool = SessionQuestions.Where(q => q.ObjectiveIds[0] == stop.Id && !reserved.Contains(q.Id)).ToArray();
            var families = pool.Select(q => q.FamilyId).Distinct().Count();
            var cards = Course.Decks.SelectMany(d => d.Notes).Where(n => n.ObjectiveIds.Contains(stop.Id)).ToArray();
            if (Refreshers.Contains(stop.Id))
            {
                Assert.InRange(families, 8, 99);
                Assert.InRange(cards.Length, 8, 12);
            }
            else
            {
                Assert.InRange(families, 10, 99);
                Assert.InRange(pool.Select(q => q.Kind).Distinct().Count(), 4, 99);
                Assert.InRange(cards.Count(n => n.Tags?.Contains("defend-it") == true), 2, 3);
            }
        });
    }
    [Fact]
    public void Full_route_and_evaluation_strand_have_explicit_budgets()
    {
        var time = StudyTime.From(Course)!;
        Assert.InRange(time.Total, 500 * 60, 600 * 60);
        var diagnostic = Course.Blueprints.Single(b => b.Id == "diagnostic");
        var guided = Course.Lessons.Sum(l => l.Minutes!.Value) + time.CrossChecks + diagnostic.Minutes;
        Assert.Equal(540 * 60, guided);
        Assert.Equal(guided / 20, Course.Lessons.Where(l => l.Id.StartsWith("evaluation-", StringComparison.Ordinal)).Sum(l => l.Minutes!.Value));
        Assert.Equal(43, Course.Lessons.Count(l => l.Id.EndsWith("-investigate", StringComparison.Ordinal)));
    }

    [Fact]
    public void Independent_paper_is_reserved_and_does_not_reuse_families()
    {
        var paper = Course.Blueprints.Single(b => b.Id == "release-defense");
        var items = paper.QuestionIds!.Select(id => Course.Questions.Single(q => q.Id == id)).ToArray();
        Assert.Equal((40, 70, 30m), (items.Length, paper.Minutes, paper.PassPoints));
        Assert.Equal(2, items.Count(q => q.ObjectiveIds.Contains("ai-in-testing")));
        Assert.Equal(12, items.Count(q => q.ScenarioId != null));
        Assert.Equal(6, items.Count(q => Refreshers.Contains(q.ObjectiveIds[0])));
        Assert.True(items.Count(q => q.Code != null) >= 15);
        Assert.Empty(Course.LessonQuestions().Intersect(paper.QuestionIds!));
        Assert.All(items, item => Assert.Single(Course.Questions, q => q.FamilyId == item.FamilyId));
    }
}
