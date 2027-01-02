namespace LearnForge.Api.Contracts.Learning;

public sealed record CourseProgressDto(
    string PackId,
    string Title,
    string Version,
    EnrollmentStatus? Enrollment,
    int LessonCount,
    string[] CompletedLessons,
    string[] RevisedLessons,
    ObjectiveMasteryDto[] Objectives,
    NextStepDto[] NextSteps,
    CourseGoalStatusDto Goal,
    DateTime? LastActivityAt,
    PackCapabilities Capabilities,
    FlashcardSummaryDto? Flashcards = null,
    StopProgress[]? Stops = null,
    // Blueprints finished as a mock exam. Only on the course page, not on the dashboard.
    string[]? FinishedExams = null);
