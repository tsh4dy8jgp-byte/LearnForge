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
        var drawn = Foundry with { Blueprints = [.. Foundry.Blueprints.Select(b => b with { QuestionIds = null, Minutes = b.Count * 3 })] };
        Assert.Equal(3 * Foundry.Questions.Count(q => q.CrossCheck is null && !asked.Contains(q.Id)), StudyTime.From(drawn)!.Practice);
    }

    [Fact] public void Questions_of_a_fixed_paper_take_the_pace_of_their_paper()
    {
        var asked = Foundry.LessonQuestions();
        var papers = Foundry.Blueprints.Select(b => b with { Minutes = b.Count * 4 }).ToArray();
        var inPapers = papers.SelectMany(b => b.QuestionIds!).ToHashSet();
        var others = Foundry.Questions.Count(q => q.CrossCheck is null && !asked.Contains(q.Id) && !inPapers.Contains(q.Id));
        // No blueprint of this pack draws from the whole bank, so the short questions count two minutes each.
        Assert.Equal(4 * inPapers.Count + 2 * others, StudyTime.From(Foundry with { Blueprints = papers })!.Practice);
    }

    [Fact] public void One_missing_estimate_makes_the_total_unknown()
    {
        Assert.Null(StudyTime.From(Foundry with { Lessons = [Foundry.Lessons[0] with { Minutes = null }, .. Foundry.Lessons[1..]] }));
        Assert.Null(StudyTime.From(Foundry with { Lessons = [] }));
    }
}
