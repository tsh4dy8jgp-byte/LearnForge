using System.ComponentModel.DataAnnotations;

namespace LearnForge.Api.Contracts.Learning;

// Version is the release the learner is reading, so an answer is never graded against a changed question.
public sealed record InlineAnswerRequest(
    [property: Required, MaxLength(64)] string RequestId,
    [property: Required, MaxLength(40)] string Version,
    [property: Required, MaxLength(100)] string QuestionId,
    Answer Answer);
