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

    // Each practice question once, at the pace the pack plans for its own sessions.
    private static int PracticeMinutes(Pack pack)
    {
        var planned = pack.Blueprints.Sum(b => b.Count);
        if (planned == 0 || !pack.Features.Practice) return 0;
        var inLessons = pack.LessonQuestions();
        var questions = pack.Questions.Count(q => q.Kind != QuestionKind.CrossCheck && !inLessons.Contains(q.Id));
        return (int)Math.Round((double)questions * pack.Blueprints.Sum(b => b.Minutes) / planned, MidpointRounding.AwayFromZero);
    }
}
