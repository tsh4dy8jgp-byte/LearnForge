using System.ComponentModel.DataAnnotations;
namespace LearnForge.Api.Contracts.Flashcards;

public sealed record FlashcardRecallRequest(
    [Required, StringLength(100, MinimumLength = 1)] string RequestId,
    [Required, StringLength(250)] string UnitId,
    [EnumDataType(typeof(ReviewRating))] ReviewRating Rating);
