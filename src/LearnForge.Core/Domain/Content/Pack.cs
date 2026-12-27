namespace LearnForge.Core;

// Readiness, goal and mastery are optional in source JSON; packs that omit them keep the exam-readiness goal.
public sealed record Pack(
    int SchemaVersion,
    string Id,
    string Version,
    string Title,
    string Description,
    string License,
    Objective[] Objectives,
    Lesson[] Lessons,
    Question[] Questions,
    Scenario[] Scenarios,
    Blueprint[] Blueprints,
    SourceReference[] Sources,
    ReadinessPolicy? Readiness = null,
    CourseGoal Goal = CourseGoal.Readiness,
    MasteryPolicy? Mastery = null,
    ProductProfile Profile = ProductProfile.Hybrid,
    PackCapabilities? Capabilities = null,
    FlashcardDeck[]? FlashcardDecks = null,
    // Opt-in: keeps fixed-paper questions out of composed and focused practice until the learner has seen them.
    // Omitted from JSON when false, so earlier releases and attempt snapshots serialize exactly as before.
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] bool ReserveFixedPapers = false,
    // Opt-in map view. Omitted when null, so packs without one serialize exactly as before.
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] CourseNetwork? Network = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public FlashcardDeck[] Decks => FlashcardDecks ?? [];
    // Older immutable releases have no profile/capabilities and retain all existing features.
    [System.Text.Json.Serialization.JsonIgnore]
    public PackCapabilities Features => Capabilities ?? (PackCapabilities.For(Profile) with { Flashcards = Decks.Length > 0 });
    public IReadOnlySet<string> PlannedStops() => Network?.PlannedStops() ?? new HashSet<string>();
    // Objectives a learner can work on now. Goals and counts use these, so planned stops never block a course.
    public Objective[] AvailableObjectives()
    {
        if (Network is null) return Objectives;
        var planned = PlannedStops();
        return Objectives.Where(o => !planned.Contains(o.Id)).ToArray();
    }
    // What a learner has to finish. Optional objectives are open to everyone and counted for nobody.
    public Objective[] RequiredObjectives() => AvailableObjectives().Where(o => !o.Optional).ToArray();
    public Lesson[] RequiredLessons()
    {
        var optional = Objectives.Where(o => o.Optional).Select(o => o.Id).ToHashSet();
        return Lessons.Where(l => l.ObjectiveIds.Length == 0 || !l.ObjectiveIds.All(optional.Contains)).ToArray();
    }
    // What to do before each objective. An optional prerequisite is replaced by its own prerequisites, so skipping it is always fine.
    public IReadOnlyDictionary<string, string[]> Needs()
    {
        var byId = Objectives.ToDictionary(o => o.Id);
        IEnumerable<string> Past(string id) => byId[id].Optional ? byId[id].Prerequisites.SelectMany(Past) : [id];
        return byId.ToDictionary(o => o.Key, o => o.Value.Prerequisites.SelectMany(Past).Distinct().ToArray());
    }
    // Questions that a lesson shows. Composed sessions leave them out; focused practice may repeat them.
    public IReadOnlySet<string> LessonQuestions() =>
        Lessons.SelectMany(l => l.Blocks).Where(b => b.QuestionId is not null).Select(b => b.QuestionId!).Concat(Predictions()).ToHashSet();
    // Guesses about the next step of a walk. They make sense only there and never count as evidence.
    public IReadOnlySet<string> Predictions() => Lessons.SelectMany(l => l.Blocks).SelectMany(b => b.Predictions()).ToHashSet();
    public IReadOnlySet<string> CrossCheckObjectives() =>
        Questions.Where(q => q.Kind == QuestionKind.CrossCheck).SelectMany(q => q.ObjectiveIds).ToHashSet();
}
