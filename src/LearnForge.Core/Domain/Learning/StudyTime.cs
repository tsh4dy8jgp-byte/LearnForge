namespace LearnForge.Core;

// How long a course takes from start to end, in minutes, from the author's own estimates.
// Flashcard reviews are left out, because they repeat for as long as the learner wants.
public sealed record StudyTime(int Total, int Lessons, int Labs, int Exercises, int CrossChecks, int Practice)
{
    // Unknown when any lesson or cross-check has no estimate, like the time of a route.
    public static StudyTime? From(Pack pack)
    {
        var checks = pack.Questions.Where(q => q.CrossCheck is not null).ToArray();
        if (pack.Lessons.Length == 0 || pack.Lessons.Any(l => l.Minutes is null) || checks.Any(q => q.CrossCheck!.Minutes is null)) return null;
        int Of(LessonRole? role) => pack.Lessons.Where(l => l.Role == role).Sum(l => l.Minutes!.Value);
        var time = new StudyTime(0, Of(null), Of(LessonRole.Lab), Of(LessonRole.Exercises), checks.Sum(q => q.CrossCheck!.Minutes!.Value), PracticeMinutes(pack));
        return time with { Total = time.Lessons + time.Labs + time.Exercises + time.CrossChecks + time.Practice };
    }

    private const double MinutesPerQuestion = 2;

    // Each practice question once. A question of a fixed paper takes the pace of its paper, because papers can hold long case studies.
    // The others take the average pace of the blueprints that draw from the whole bank.
    private static int PracticeMinutes(Pack pack)
    {
        if (pack.Blueprints.Length == 0 || !pack.Features.Practice) return 0;
        var inLessons = pack.LessonQuestions();
        var drawn = pack.Blueprints.Where(b => b.QuestionIds is null).ToArray();
        var pace = drawn.Sum(b => b.Count) is > 0 and var count ? (double)drawn.Sum(b => b.Minutes) / count : MinutesPerQuestion;
        var papers = pack.Blueprints.Where(b => b.QuestionIds is not null)
            .SelectMany(b => b.QuestionIds!.Select(id => (Id: id, Pace: (double)b.Minutes / b.Count)))
            .ToLookup(q => q.Id, q => q.Pace);
        var minutes = pack.Questions.Where(q => q.Kind != QuestionKind.CrossCheck && !inLessons.Contains(q.Id))
            .Sum(q => papers.Contains(q.Id) ? papers[q.Id].Average() : pace);
        return (int)Math.Round(minutes, MidpointRounding.AwayFromZero);
    }
}
