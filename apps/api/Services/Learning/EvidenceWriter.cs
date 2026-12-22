namespace LearnForge.Api.Services.Learning;

public static class EvidenceWriter
{
    public static bool IsAnswered(Answer? answer) =>
        answer is not null && (answer.Selected.Length > 0 || answer.Slots.Count > 0 || !string.IsNullOrWhiteSpace(answer.Text));

    // Mock answers always count (unanswered is incorrect); learning answers count only when the learner answered.
    public static bool Countable(EvidenceSource source, bool answered) => source == EvidenceSource.MockSubmission || answered;

    public static EvidenceRecord Record(Attempt attempt, Question question, Answer? answer, Grade grade, EvidenceSource source, DateTime at) => new()
    {
        UserId = attempt.UserId, PackId = attempt.PackId, ReleaseId = attempt.PackReleaseId, AttemptId = attempt.Id,
        QuestionId = question.Id, FamilyId = question.FamilyId, ObjectiveIds = question.ObjectiveIds, Source = source,
        Answered = IsAnswered(answer), FullyCorrect = grade.FullyCorrect, Earned = grade.Earned, Possible = grade.Possible, At = at
    };

    // One part of a cross-check's first run, against that part's own skill. The family is per part: mastery keeps only the
    // latest answer in a family, so a shared one would let the parts overwrite each other.
    public static EvidenceRecord Part(Attempt attempt, Question question, CrossCheckPart part, bool held, DateTime at) => new()
    {
        UserId = attempt.UserId, PackId = attempt.PackId, ReleaseId = attempt.PackReleaseId, AttemptId = attempt.Id,
        QuestionId = question.Id, PartId = part.SlotId, FamilyId = question.FamilyId + "/" + part.SlotId, ObjectiveIds = part.ObjectiveIds,
        Source = EvidenceSource.CrossCheck, Answered = true, FullyCorrect = held, Earned = held ? 1 : 0, Possible = 1, At = at
    };
}
