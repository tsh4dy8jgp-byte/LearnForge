namespace LearnForge.Api.Contracts.Learning;

// The questions and cards inside one lesson, for a signed-in learner. Questions carry no keys; Results holds the learner's
// latest graded answer to each question, and Cards the review state of each card.
public sealed record LessonActivitiesDto(
    string Version,
    DeliveryQuestion[] Questions,
    Dictionary<string, InlineResultDto> Results,
    FlashcardStatusDto[] Cards);
