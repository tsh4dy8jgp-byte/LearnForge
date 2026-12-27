namespace LearnForge.Api.Contracts.Learning;

// Counted is true for the first try only; later tries are graded but add no evidence.
public sealed record InlineResultDto(
    string AttemptId,
    Answer Answer,
    Grade Grade,
    bool Counted,
    DateTime At);
