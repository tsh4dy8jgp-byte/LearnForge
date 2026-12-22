using System.ComponentModel.DataAnnotations;

namespace LearnForge.Api.Contracts.Attempts;

public sealed record RunRequest(
    int Revision,
    [property: Required, MaxLength(64)] string RequestId,
    [property: Required, MaxLength(100)] string QuestionId,
    [property: Required] Dictionary<string, string> Slots);
