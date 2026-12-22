using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace LearnForge.Api.Services.Attempts;

// Questions inside lessons. Each answer is an attempt of its own that completes at once, so it never holds the active
// session, and it stays out of history, counts and readiness.
public sealed class InlineAnswerService(AppDb db, LearningRecordService learning, FlashcardService flashcards, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<LessonActivitiesDto> Activities(string user, string packId, string lessonId)
    {
        var (release, lesson) = await Lesson(packId, lessonId);
        var questions = Questions(release.Pack, lesson);
        var results = new Dictionary<string, InlineResultDto>();
        foreach (var question in questions)
        {
            var latest = await db.Attempts.AsNoTracking()
                .Where(a => a.UserId == user && a.PackId == packId && a.InlineQuestionId == question.Id)
                .OrderByDescending(a => a.StartedAt).ThenByDescending(a => a.Id).FirstOrDefaultAsync();
            if (latest is not null) results[question.Id] = await Result(latest);
        }
        var cardIds = lesson.Blocks.Where(b => b.CardId is not null).Select(b => b.CardId!).ToHashSet();
        var cards = cardIds.Count == 0 ? [] : (await flashcards.Summary(user, release.Pack)).Cards.Where(c => cardIds.Contains(c.UnitId)).ToArray();
        return new(release.Pack.Version, questions.Select(q => DeliveryQuestion.From(Arrange(user, q))).ToArray(), results, cards);
    }

    public async Task<InlineResultDto> Answer(string user, string packId, string lessonId, InlineAnswerRequest request)
    {
        if (!Guid.TryParse(request.RequestId, out _)) throw new DomainError(400, "A UUID request ID is required.");
        var replay = await db.Attempts.AsNoTracking().SingleOrDefaultAsync(a => a.UserId == user && a.StartKey == request.RequestId);
        if (replay is not null)
        {
            if (replay.Mode != AssessmentMode.Inline || replay.PackId != packId || replay.InlineQuestionId != request.QuestionId
                || Json.Write(AttemptService.Answers(replay)[request.QuestionId]) != Json.Write(request.Answer))
                throw new DomainError(409, "Request ID was reused with a different answer.");
            return await Result(replay);
        }
        var (release, lesson) = await Lesson(packId, lessonId);
        var pack = release.Pack;
        if (pack.Version != request.Version) throw new DomainError(409, "This lesson changed. Reload the course before answering.");
        var question = Questions(pack, lesson).FirstOrDefault(q => q.Id == request.QuestionId) ?? throw new DomainError(400, "Question is not in this lesson.");
        if (Grader.Validate(question, request.Answer) is { } error) throw new DomainError(400, error);
        if (!request.Answer.HasResponse) throw new DomainError(400, "Answer the question first.");

        var grade = Grader.Score(question, request.Answer);
        // The first try is the unaided one. After it the learner has seen the key, so another try proves nothing.
        var first = !await db.Evidence.AnyAsync(e => e.UserId == user && e.PackId == packId && e.QuestionId == question.Id && e.Source == EvidenceSource.Inline);
        var at = Now;
        var blueprint = new Blueprint("inline", lesson.Title, 1, 1, AssessmentSize.Short, question.ObjectiveIds, []);
        var attempt = new Attempt
        {
            UserId = user, PackReleaseId = release.ReleaseId, PackId = packId, StartKey = request.RequestId, InlineQuestionId = question.Id,
            Mode = AssessmentMode.Inline, Size = AssessmentSize.Short, Status = AttemptStatus.Completed, StartedAt = at, Deadline = at, CompletedAt = at,
            SnapshotJson = Json.Write(new AttemptSnapshot(pack.Title, pack.Version, pack.Objectives, [], blueprint, [Arrange(user, question)], pack.Readiness ?? new(), pack.Goal)),
            AnswersJson = Json.Write(new Dictionary<string, Answer> { [question.Id] = request.Answer }),
            FeedbackJson = Json.Write(new Dictionary<string, Grade> { [question.Id] = grade }),
            Earned = grade.Earned, Possible = grade.Possible, CorrectPercent = grade.FullyCorrect ? 100 : 0
        };
        db.Attempts.Add(attempt);
        if (first) db.Evidence.Add(EvidenceWriter.Record(attempt, question, request.Answer, grade, EvidenceSource.Inline, at));
        await learning.Touch(user, packId);
        await db.SaveChangesAsync();
        return new(attempt.Id, request.Answer, grade, first, at);
    }

    private async Task<InlineResultDto> Result(Attempt attempt) => new(attempt.Id, AttemptService.Answers(attempt)[attempt.InlineQuestionId!],
        Json.Read<Dictionary<string, Grade>>(attempt.FeedbackJson)[attempt.InlineQuestionId!],
        await db.Evidence.AnyAsync(e => e.AttemptId == attempt.Id), attempt.StartedAt);

    private async Task<(ReleaseView Release, Lesson Lesson)> Lesson(string packId, string lessonId)
    {
        var release = await learning.Release(packId);
        return (release, release.Pack.Lessons.FirstOrDefault(l => l.Id == lessonId) ?? throw new DomainError(404, "Lesson not found."));
    }

    private static Question[] Questions(Pack pack, Lesson lesson)
    {
        var bank = pack.Questions.ToDictionary(q => q.Id);
        return lesson.Blocks.Where(b => b.QuestionId is not null).Select(b => bank[b.QuestionId!]).ToArray();
    }

    // The same learner always sees the same order, so options don't move when the lesson reloads.
    private static Question Arrange(string user, Question q)
    {
        Option[] Order(IEnumerable<Option> options) => options.OrderBy(o =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{user}\n{q.Id}\n{o.Id}"))), StringComparer.Ordinal).ToArray();
        var options = Order(q.Options);
        if (q.Kind == QuestionKind.Sequence && options.Select(o => o.Id).SequenceEqual(q.Grading.Correct)) options = [.. options.Skip(1), options[0]];
        return q with { Options = options, Slots = q.Slots.Select(s => s with { Options = Order(s.Options) }).ToArray() };
    }
}
