using LearnForge.Core;
using Xunit;

namespace LearnForge.Tests;

/// <summary>Promises of the .NET test automation course that neither the compiler nor the linter checks.</summary>
public class DotnetCourseTests
{
    private static readonly Pack Course = TestApi.LoadPack("dotnet-test-automation");
    private static readonly string[] Refreshers = ["csharp-language", "objects-and-collections", "test-runner-basics", "api-testing-basics"];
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

    [Fact]
    public void Every_stop_has_enough_practice_and_cards()
    {
        Assert.All(Course.AvailableObjectives().Where(o => o.Id != "diagnostic"), stop =>
        {
            Assert.InRange(SessionQuestions.Where(q => q.ObjectiveIds[0] == stop.Id).Select(q => q.FamilyId).Distinct().Count(), 4, 99);
            var cards = Course.Decks.SelectMany(d => d.Notes).Where(n => n.ObjectiveIds.Contains(stop.Id)).ToArray();
            if (Refreshers.Contains(stop.Id)) Assert.InRange(cards.Length, 8, 12);
            else Assert.InRange(cards.Count(n => n.Tags?.Contains("defend-it") == true), 2, 3);
        });
    }
}
