using System.Security.Cryptography;
using System.Text;
using LearnForge.Core;
using Microsoft.EntityFrameworkCore;

namespace LearnForge.Api.Services.Attempts;

public sealed class AttemptService(AppDb db, TimeProvider clock, ReleaseCache releases, LearningRecordService learning)
{
    public DateTime Now => clock.GetUtcNow().UtcDateTime;
    public static AttemptSnapshot Snapshot(Attempt a) => Json.Read<AttemptSnapshot>(a.SnapshotJson);
    public static Dictionary<string, Answer> Answers(Attempt a) => Json.Read<Dictionary<string, Answer>>(a.AnswersJson);
    // Preserve the section indexes stored for attempts created before membership was snapshotted.
    private static Dictionary<string, string> QuestionSections(AttemptSnapshot snapshot) =>
        snapshot.QuestionSections ?? snapshot.Questions.ToDictionary(q => q.Id, q => q.ScenarioId ?? "general");

    public async Task<Attempt> Find(string user, string id)
    {
        var a = await db.Attempts.SingleOrDefaultAsync(x => x.Id == id && x.UserId == user)
            ?? throw new DomainError(404, "Attempt not found.");
        await Expire(a);
        return a;
    }
    public async Task Expire(Attempt a, CancellationToken cancellation = default)
    {
        if (a.Status == AttemptStatus.InProgress && a.Mode == AssessmentMode.Mock && a.Deadline <= Now)
        {
            await Finish(a, true, cancellation);
            await db.SaveChangesAsync(cancellation);
        }
    }

    public async Task<Attempt> Start(string user, StartRequest request)
    {
        if (!Guid.TryParse(request.RequestId, out _)) throw new DomainError(400, "Invalid session settings.");
        if (request.Mode is not (AssessmentMode.Mock or AssessmentMode.Learn)) throw new DomainError(400, "Lesson questions are answered inside their lesson.");
        if (request.Mode == AssessmentMode.Mock && request.Focus is not null) throw new DomainError(400, "Focused practice uses learning mode.");
        if ((request.Focus is PracticeFocus.Objective or PracticeFocus.CrossCheck) != (request.ObjectiveId is not null)) throw new DomainError(400, "Objective practice needs exactly one objective.");
        var crossCheck = request.Focus == PracticeFocus.CrossCheck;
        if (!crossCheck && string.IsNullOrWhiteSpace(request.BlueprintId)) throw new DomainError(400, "Choose a session.");
        var replay = await db.Attempts.SingleOrDefaultAsync(a => a.UserId == user && a.StartKey == request.RequestId);
        if (replay is not null)
        {
            if (replay.PackId != request.PackId || replay.Mode != request.Mode || replay.Focus != request.Focus
                || replay.FocusObjectiveId != request.ObjectiveId || (!crossCheck && Snapshot(replay).Blueprint.Id != request.BlueprintId))
                throw new DomainError(409, "This request ID already belongs to another session.");
            await Expire(replay);
            return replay;
        }
        var release = await releases.Latest(db, request.PackId) ?? throw new DomainError(404, "Course not found.");
        // An open cross-check has its own key, so it never blocks a mock or another interchange.
        var activeKey = crossCheck ? $"{user}:{request.PackId}:check:{request.ObjectiveId}" : user + ":" + request.PackId;
        var active = await db.Attempts.SingleOrDefaultAsync(a => a.ActiveKey == activeKey);
        if (active is not null)
        {
            await Expire(active);
            if (active.Status == AttemptStatus.InProgress) throw new DomainError(409, $"Resume or finish your existing session: {active.Id}");
        }
        var pack = release.Pack;
        if ((request.Mode == AssessmentMode.Mock && !pack.Features.Assessments) ||
            (request.Mode == AssessmentMode.Learn && !pack.Features.Practice))
            throw new DomainError(400, "This pack does not support the requested session mode.");
        var check = !crossCheck ? null : pack.Questions.FirstOrDefault(q => q.Kind == QuestionKind.CrossCheck && q.ObjectiveIds.Contains(request.ObjectiveId!))
            ?? throw new DomainError(400, "This stop has no cross-check.");
        var blueprint = check is not null
            ? new Blueprint("cross-check", pack.Objectives.Single(o => o.Id == request.ObjectiveId).Title, 1, check.CrossCheck!.Minutes ?? 30, AssessmentSize.Short, check.ObjectiveIds, [])
            : pack.Blueprints.FirstOrDefault(b => b.Id == request.BlueprintId) ?? throw new DomainError(400, "Unknown blueprint.");
        if (request.Mode == AssessmentMode.Learn && PaperReservation.RequiresMock(pack, blueprint))
            throw new DomainError(400, "This paper is available only as a mock exam.");
        // The ledger holds every question of every finished attempt, so it is also the exposure history.
        var history = await db.Evidence.AsNoTracking().Where(e => e.UserId == user && e.PackId == request.PackId)
            .Select(e => new EvidenceRow(e.Id, e.QuestionId, e.FamilyId, e.ObjectiveIds, e.Source, e.Answered, e.FullyCorrect, e.At)).ToListAsync();
        var seen = history.Select(e => e.FamilyId).ToHashSet();
        var chosen = check is not null ? [check] : request.Focus is { } focus
            ? Focused(pack, blueprint, request, focus, history, seen)
            : Compose(pack, blueprint, seen, request.RequestId);
        chosen = chosen.OrderBy(q => q.ScenarioId is null ? 0 : 1).ThenBy(q => q.ScenarioId).Select(Shuffle).ToArray();
        // Keep the original standalone label where possible. A colon cannot appear in a scenario ID.
        var standaloneSection = chosen.Any(q => q.ScenarioId == "general") ? ":general" : "general";
        var questionSections = chosen.ToDictionary(q => q.Id, q => q.ScenarioId ?? standaloneSection);
        var snapshot = new AttemptSnapshot(pack.Title, pack.Version, pack.Objectives, pack.Scenarios, blueprint, chosen,
            pack.Readiness ?? new(), pack.Goal, questionSections);
        var startedAt = Now;
        var attempt = new Attempt
        {
            UserId = user, PackReleaseId = release.ReleaseId, PackId = pack.Id, StartKey = request.RequestId,
            ActiveKey = activeKey, Mode = request.Mode, Size = blueprint.Size, Focus = request.Focus,
            FocusObjectiveId = request.ObjectiveId, StartedAt = startedAt, Deadline = startedAt.AddMinutes(blueprint.Minutes),
            SnapshotJson = Json.Write(snapshot), FreshPercent = chosen.Count(q => !seen.Contains(q.FamilyId)) * 100m / chosen.Length
        };
        db.Attempts.Add(attempt);
        db.Audit.Add(new() { ActorId = user, Action = "attempt.started", ResourceId = attempt.Id });
        await learning.Touch(user, pack.Id);
        await db.SaveChangesAsync();
        return attempt;
    }

    // Validation proves every blueprint can be composed, and the constraints do not depend on the seed, but the bounded
    // search can still run out of steps for an unlucky seed. A new request ID is a new seed, so ask the learner to retry.
    private static Question[] Compose(Pack pack, Blueprint blueprint, HashSet<string> seen, string seed)
    {
        try { return ExamComposer.Compose(pack, blueprint, seen, seed); }
        catch (InvalidOperationException) { throw new DomainError(409, "This session could not be assembled. Start again; if it keeps failing, contact the course publisher."); }
    }

    private sealed record EvidenceRow(
        long Id,
        string QuestionId,
        string FamilyId,
        string[] ObjectiveIds,
        EvidenceSource Source,
        bool Answered,
        bool FullyCorrect,
        DateTime At);

    private Question[] Focused(Pack pack, Blueprint blueprint, StartRequest request, PracticeFocus focus, List<EvidenceRow> history, HashSet<string> seen)
    {
        var countable = history.Where(e => EvidenceWriter.Countable(e.Source, e.Answered)).ToArray();
        // A question counts as missed when its most recent countable answer was not fully correct.
        var missed = countable.GroupBy(e => e.QuestionId)
            .Where(g => !g.OrderByDescending(e => e.At).ThenByDescending(e => e.Id).First().FullyCorrect)
            .Select(g => g.Key).ToHashSet();
        var hidden = PaperReservation.HiddenFamilies(pack, seen);
        var predictions = pack.Predictions();
        var standalone = pack.Questions.Where(q => q.ScenarioId == null && q.Kind != QuestionKind.CrossCheck && !predictions.Contains(q.Id) && !hidden.Contains(q.FamilyId));
        IEnumerable<Question> pool;
        Func<Question, int> tier;
        switch (focus)
        {
            case PracticeFocus.Mistakes:
                pool = standalone.Where(q => missed.Contains(q.Id));
                tier = _ => 0;
                break;
            case PracticeFocus.Weak:
                var mastery = MasteryEvaluator.Evaluate(pack.Objectives,
                    countable.Select(e => new MasteryEvidence(e.Id, e.FamilyId, e.ObjectiveIds, e.FullyCorrect, e.Source == EvidenceSource.MockSubmission, e.At)),
                    pack.Mastery ?? new(), Now);
                var weak = mastery.Where(m => m.Considered > 0).OrderBy(m => (decimal)m.Correct / m.Considered)
                    .ThenBy(m => m.ObjectiveId, StringComparer.Ordinal).Take(2).Select(m => m.ObjectiveId).ToHashSet();
                pool = standalone.Where(q => q.ObjectiveIds.Any(weak.Contains));
                tier = q => seen.Contains(q.FamilyId) ? 1 : 0;
                break;
            default:
                if (!pack.Objectives.Any(o => o.Id == request.ObjectiveId)) throw new DomainError(400, "Unknown objective.");
                pool = standalone.Where(q => q.ObjectiveIds.Contains(request.ObjectiveId!));
                // Unseen families first, then earlier mistakes, then everything else.
                tier = q => !seen.Contains(q.FamilyId) ? 0 : missed.Contains(q.Id) ? 1 : 2;
                break;
        }
        var chosen = pool.OrderBy(tier).ThenBy(q => SeededOrder(request.RequestId, q.Id), StringComparer.Ordinal).Take(blueprint.Count).ToArray();
        if (chosen.Length == 0) throw new DomainError(409, focus == PracticeFocus.Objective
            ? "This objective has no standalone practice questions yet; its questions are part of case studies. Try a balanced session."
            : "Complete an assessment first to build targeted practice evidence.");
        return chosen;
    }

    // Deterministic per request, like ExamComposer, so a replayed start selects the same questions.
    private static string SeededOrder(string seed, string id) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(seed + id)));

    private static Question Shuffle(Question q)
    {
        var options = q.Options.OrderBy(_ => Guid.NewGuid()).ToArray();
        if (q.Kind == QuestionKind.Sequence && options.Select(o => o.Id).SequenceEqual(q.Grading.Correct)) options = options.Skip(1).Append(options[0]).ToArray();
        return q with { Options = options, Slots = q.Slots.Select(s => s with { Options = s.Options.OrderBy(_ => Guid.NewGuid()).ToArray() }).ToArray() };
    }

    public async Task Save(Attempt a, ResponseRequest request)
    {
        if (!Guid.TryParse(request.RequestId, out _)) throw new DomainError(400, "A UUID request ID is required.");
        var payload = Json.Write(request);
        var replay = await db.Responses.SingleOrDefaultAsync(e => e.AttemptId == a.Id && e.RequestId == request.RequestId);
        if (replay is not null)
        {
            if (replay.Payload != payload) throw new DomainError(409, "Request ID was reused with a different answer.");
            return;
        }
        Writable(a, request.Revision);
        var snapshot = Snapshot(a);
        var q = snapshot.Questions.FirstOrDefault(q => q.Id == request.QuestionId) ?? throw new DomainError(400, "Question is not in this attempt.");
        if (snapshot.Blueprint.LockSections && a.Mode == AssessmentMode.Mock)
        {
            var membership = QuestionSections(snapshot);
            var currentSection = snapshot.Questions.Select(question => membership[question.Id]).Distinct().ElementAt(a.SectionIndex);
            if (membership[q.Id] != currentSection) throw new DomainError(409, "This section is locked.");
        }
        var feedback = Json.Read<Dictionary<string, Grade>>(a.FeedbackJson);
        if (feedback.ContainsKey(q.Id)) throw new DomainError(409, "This answer was checked and is locked.");
        if (Grader.Validate(q, request.Answer) is { } error) throw new DomainError(400, error);
        if (request.Check && a.Mode != AssessmentMode.Learn) throw new DomainError(400, "Mock answers are released after submission.");
        if (request.Check && q.Kind == QuestionKind.CrossCheck) throw new DomainError(400, "Run a cross-check to see its results.");
        var answers = Answers(a);
        answers[q.Id] = request.Answer;
        a.AnswersJson = Json.Write(answers);
        if (request.Check)
        {
            var grade = Grader.Score(q, request.Answer);
            feedback[q.Id] = grade;
            a.FeedbackJson = Json.Write(feedback);
            db.Evidence.Add(EvidenceWriter.Record(a, q, request.Answer, grade, EvidenceSource.LearningCheck, Now));
        }
        a.Revision++;
        db.Responses.Add(new() { AttemptId = a.Id, RequestId = request.RequestId, Payload = payload });
        await db.SaveChangesAsync();
    }

    // Looks up the author's outcome for the chosen parts. The first run is the learner's unaided try, so only it writes
    // evidence for the parts. A run that passes finishes the attempt and writes the whole-check row.
    public async Task<RunResultDto> Run(Attempt a, RunRequest request)
    {
        if (!Guid.TryParse(request.RequestId, out _)) throw new DomainError(400, "A UUID request ID is required.");
        var replay = await db.Responses.SingleOrDefaultAsync(e => e.AttemptId == a.Id && e.RequestId == request.RequestId);
        if (replay is not null)
        {
            // An ordinary saved answer has another shape, so its stored text can never match a run.
            StoredRun? stored = null;
            try { stored = Json.Read<StoredRun>(replay.Payload); } catch (System.Text.Json.JsonException) { }
            if (stored is null || Fingerprint(stored.Request) != Fingerprint(request)) throw new DomainError(409, "Request ID was reused with a different run.");
            return stored.Result;
        }
        if (a.Mode != AssessmentMode.Learn) throw new DomainError(400, "Cross-checks run only in learning mode.");
        Writable(a, request.Revision);
        var q = Snapshot(a).Questions.FirstOrDefault(q => q.Id == request.QuestionId) ?? throw new DomainError(400, "Question is not in this attempt.");
        if (q.CrossCheck is null) throw new DomainError(400, "This question is not a cross-check.");
        var answer = new Answer([], request.Slots);
        if (Grader.Validate(q, answer) is { } error) throw new DomainError(400, error);
        if (request.Slots.Count != q.Slots.Length) throw new DomainError(400, "Choose an option for every part.");
        var result = CrossCheckRunner.Run(q, request.Slots);
        var answers = Answers(a);
        answers[q.Id] = answer;
        a.AnswersJson = Json.Write(answers);
        a.Runs++;
        if (a.Runs == 1)
            foreach (var part in q.CrossCheck.Parts)
                db.Evidence.Add(EvidenceWriter.Part(a, q, part, result.Parts.Single(p => p.SlotId == part.SlotId).Held, Now));
        if (result.Passed) await Finish(a, false); // Also raises the revision.
        else a.Revision++;
        var view = new RunResultDto(a.Revision, a.Runs, result.Passed,
            result.Situations.Select(s => new RunSituationDto(s.SituationId, s.Status, s.Cells)).ToArray(), result.Parts);
        db.Responses.Add(new() { AttemptId = a.Id, RequestId = request.RequestId, Payload = Json.Write(new StoredRun(request, view)) });
        await db.SaveChangesAsync();
        return view;
    }

    private static string Fingerprint(RunRequest r) =>
        $"{r.Revision}\n{r.QuestionId}\n{string.Join('\n', r.Slots.OrderBy(s => s.Key, StringComparer.Ordinal).Select(s => s.Key + "=" + s.Value))}";

    public async Task Submit(Attempt a, int revision)
    {
        if (a.Status == AttemptStatus.Completed) return;
        Writable(a, revision);
        await Finish(a, false);
        await db.SaveChangesAsync();
    }
    public async Task NextSection(Attempt a, int revision)
    {
        Writable(a, revision);
        var snapshot = Snapshot(a);
        if (!snapshot.Blueprint.LockSections || a.Mode != AssessmentMode.Mock ||
            a.SectionIndex >= QuestionSections(snapshot).Values.Distinct().Count() - 1)
            throw new DomainError(400, "No section transition is available.");
        a.SectionIndex++; a.Revision++;
        db.Audit.Add(new() { ActorId = a.UserId, Action = "attempt.sectionLocked", ResourceId = a.Id });
        await db.SaveChangesAsync();
    }
    private static void Writable(Attempt a, int revision)
    {
        if (a.Status != AttemptStatus.InProgress) throw new DomainError(409, "This attempt is already complete.");
        if (a.Revision != revision) throw new DomainError(409, "A newer response exists. Reload the attempt before saving.");
    }
    private async Task Finish(Attempt a, bool timedOut, CancellationToken cancellation = default)
    {
        var s = Snapshot(a); var answers = Answers(a);
        var grades = s.Questions.Select(q => Grader.Score(q, answers.GetValueOrDefault(q.Id))).ToArray();
        var completedAt = Now;
        a.Status = AttemptStatus.Completed; a.ActiveKey = null; a.CompletedAt = completedAt; a.TimedOut = timedOut;
        a.Earned = grades.Sum(g => g.Earned); a.Possible = grades.Sum(g => g.Possible);
        a.CorrectPercent = grades.Count(g => g.FullyCorrect) * 100m / grades.Length;
        a.Eligible = s.Goal == CourseGoal.Readiness && a.Mode == AssessmentMode.Mock && !timedOut && a.FreshPercent >= s.Readiness.MinimumFreshPercent
            && (a.Size != AssessmentSize.Short || s.Readiness.ShortAttempts > 0);
        a.Revision++;
        db.Audit.Add(new() { ActorId = a.UserId, Action = timedOut ? "attempt.expired" : "attempt.submitted", ResourceId = a.Id });
        // Rows are saved with the transition, so the Revision concurrency token covers both.
        // Any question without a row gets one, including checks made before the ledger existed.
        var feedback = Json.Read<Dictionary<string, Grade>>(a.FeedbackJson);
        var recorded = (await db.Evidence.Where(e => e.AttemptId == a.Id).Select(e => new { e.QuestionId, e.PartId }).ToListAsync(cancellation))
            .Where(e => e.PartId == "").Select(e => e.QuestionId).ToHashSet(); // Part rows don't stand in for the whole question.
        foreach (var (question, grade) in s.Questions.Zip(grades))
        {
            if (recorded.Contains(question.Id)) continue;
            var source = question.Kind == QuestionKind.CrossCheck ? EvidenceSource.CrossCheck
                : feedback.ContainsKey(question.Id) ? EvidenceSource.LearningCheck
                : a.Mode == AssessmentMode.Mock ? EvidenceSource.MockSubmission : EvidenceSource.LearningSubmission;
            var row = EvidenceWriter.Record(a, question, answers.GetValueOrDefault(question.Id), grade, source, completedAt);
            // Parts chosen but never run are not evidence.
            if (question.Kind == QuestionKind.CrossCheck) { row.Runs = a.Runs; row.Answered &= a.Runs > 0; }
            db.Evidence.Add(row);
        }
    }

    public AttemptView View(Attempt a)
    {
        var s = Snapshot(a); var answers = Answers(a);
        var membership = QuestionSections(s);
        var sections = s.Questions.Select(question => membership[question.Id]).Distinct().ToArray();
        var complete = a.Status == AttemptStatus.Completed;
        var results = complete ? s.Questions.ToDictionary(q => q.Id, q => Grader.Score(q, answers.GetValueOrDefault(q.Id))) : null;
        var summary = complete ? new AttemptResultSummary(a.Earned, a.Possible,
            a.Possible == 0 ? 0 : a.Earned * 100 / a.Possible, a.CorrectPercent, a.Eligible, a.FreshPercent,
            a.Mode == AssessmentMode.Mock ? s.Blueprint.PassPoints : null,
            a.Mode == AssessmentMode.Mock && s.Blueprint.PassPoints is { } pass ? a.Earned >= pass : null, ConfidenceReport.Build(answers, results!)) : null;
        return new AttemptView(a.Id, a.PackId, s.Title, s.Version, a.Mode, a.Size, a.Status, a.Revision,
            // SQLite materializes UTC timestamps as Unspecified; the wire value must retain UTC on reload.
            DateTime.SpecifyKind(a.StartedAt, DateTimeKind.Utc), DateTime.SpecifyKind(a.Deadline, DateTimeKind.Utc),
            a.CompletedAt is { } completedAt ? DateTime.SpecifyKind(completedAt, DateTimeKind.Utc) : null, a.SectionIndex, sections,
            s.Blueprint.LockSections && a.Mode == AssessmentMode.Mock, a.TimedOut, a.Focus,
            s.Questions.Select(DeliveryQuestion.From).ToArray(), s.Scenarios, s.Objectives, answers,
            Json.Read<Dictionary<string, Grade>>(a.FeedbackJson), Now, results, summary, s.Goal, membership, a.Runs, a.FocusObjectiveId);
    }
}
