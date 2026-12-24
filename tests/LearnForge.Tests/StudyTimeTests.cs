using LearnForge.Core;
using Xunit;

namespace LearnForge.Tests;

public sealed class StudyTimeTests
{
    private static readonly Pack Foundry = TestApi.LoadPack("microsoft-foundry");

    [Fact] public void The_total_is_the_sum_of_its_parts()
    {
        var time = StudyTime.From(Foundry)!;
        Assert.Equal(Foundry.Lessons.Sum(l => l.Minutes!.Value), time.Lessons + time.Labs + time.Exercises);
        Assert.Equal(Foundry.Lessons.Where(l => l.Id.EndsWith("-lab", StringComparison.Ordinal)).Sum(l => l.Minutes), time.Labs);
        Assert.Equal(6 * 20, time.CrossChecks);
        Assert.Equal(time.Total, time.Lessons + time.Labs + time.Exercises + time.CrossChecks + time.Practice);
    }

    [Fact] public void Practice_counts_each_question_outside_the_lessons_once_at_the_pace_of_the_sessions()
    {
        var asked = Foundry.LessonQuestions();
        // Every session of this pack plans two minutes for a question.
        Assert.All(Foundry.Blueprints, b => Assert.Equal(b.Count * 2, b.Minutes));
        Assert.Equal(2 * Foundry.Questions.Count(q => q.CrossCheck is null && !asked.Contains(q.Id)), StudyTime.From(Foundry)!.Practice);
    }

    [Fact] public void One_missing_estimate_makes_the_total_unknown()
    {
        Assert.Null(StudyTime.From(Foundry with { Lessons = [Foundry.Lessons[0] with { Minutes = null }, .. Foundry.Lessons[1..]] }));
        Assert.Null(StudyTime.From(Foundry with { Lessons = [] }));
    }
}
