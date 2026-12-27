namespace LearnForge.Api.Contracts.Content;

// Public course data only; personal progress lives under /api/me/courses/{id}.
public sealed record CourseCatalogDto(
    string Id,
    string Title,
    string Description,
    string Version,
    string License,
    Objective[] Objectives,
    Lesson[] Lessons,
    Blueprint[] Blueprints,
    SourceReference[] Sources,
    ReadinessPolicy Readiness,
    CourseGoal Goal,
    int QuestionCount,
    ProductProfile Profile,
    PackCapabilities Capabilities,
    FlashcardDeck[]? FlashcardDecks = null,
    FlashcardUnit[]? Flashcards = null,
    FlashcardExportOptions? FlashcardExportDefaults = null,
    IReadOnlyDictionary<string, string>? LessonHashes = null,
    string[]? MockOnlyBlueprintIds = null,
    CourseNetwork? Network = null,
    CourseDesign? Design = null,
    string[]? CrossCheckObjectiveIds = null,
    StudyTime? StudyTime = null)
{
    public static CourseCatalogDto From(Pack pack, IReadOnlyDictionary<string, string>? lessonHashes = null, CourseDesign? design = null) => new(pack.Id, pack.Title, pack.Description, pack.Version,
        pack.License, pack.Objectives, pack.Lessons, pack.Blueprints, pack.Sources, pack.Readiness ?? new(),
        pack.Goal, pack.Questions.Length, pack.Profile, pack.Features, pack.Decks, LearnForge.Core.Flashcards.Expand(pack),
        pack.Features.Flashcards ? new() : null, lessonHashes,
        pack.Blueprints.Where(b => PaperReservation.RequiresMock(pack, b)).Select(b => b.Id).ToArray(),
        pack.Network, design, pack.Network is null ? null : pack.CrossCheckObjectives().ToArray(),
        LearnForge.Core.StudyTime.From(pack));
}
