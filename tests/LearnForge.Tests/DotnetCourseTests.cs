using LearnForge.Core;
using Xunit;

namespace LearnForge.Tests;

/// <summary>Promises of the .NET test automation course that neither the compiler nor the linter checks.</summary>
public class DotnetCourseTests
{
    private static readonly Pack Course = TestApi.LoadPack("dotnet-test-automation");
    private static readonly string[] Refreshers = ["csharp-language", "objects-and-collections", "test-runner-basics", "api-testing-basics"];
    private const string CrossCheck = "safe-retry";
    private static readonly string[] WeekOne = ["types-and-memory", "generics-and-linq", "errors-files-config"];
    private static IEnumerable<Question> SessionQuestions => Course.Questions.Where(q => !Course.LessonQuestions().Contains(q.Id));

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
        Assert.All(Course.AvailableObjectives().Where(o => o.Id is not ("diagnostic" or CrossCheck) && !Refreshers.Contains(o.Id)), stop =>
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
        Assert.All(Course.AvailableObjectives().Where(o => o.Id is not ("diagnostic" or CrossCheck)), stop =>
        {
            Assert.InRange(SessionQuestions.Where(q => q.ObjectiveIds[0] == stop.Id && !q.Id.StartsWith("checkpoint-", StringComparison.Ordinal)).Select(q => q.FamilyId).Distinct().Count(), 4, 99);
            var cards = Course.Decks.SelectMany(d => d.Notes).Where(n => n.ObjectiveIds.Contains(stop.Id)).ToArray();
            if (Refreshers.Contains(stop.Id)) Assert.InRange(cards.Length, 8, 12);
            else Assert.InRange(cards.Count(n => n.Tags?.Contains("defend-it") == true), 2, 3);
        });
    }
}
