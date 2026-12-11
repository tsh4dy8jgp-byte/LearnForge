using System.ComponentModel.DataAnnotations;

namespace LearnForge.Api.Contracts.Learning;

public sealed record LessonCompletionRequest(
    [property: Required, StringLength(64, MinimumLength = 64), RegularExpression("[a-f0-9]{64}")] string ContentHash);
