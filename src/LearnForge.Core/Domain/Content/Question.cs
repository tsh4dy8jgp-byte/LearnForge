namespace LearnForge.Core;

// Code is the program a CodeOutput question asks about, or an optional exhibit shown with a single, multiple, matching or dropdown question.
public sealed record Question(
    string Id,
    string FamilyId,
    QuestionKind Kind,
    string Prompt,
    string[] ObjectiveIds,
    Option[] Options,
    Slot[] Slots,
    int SelectCount,
    bool Reuse,
    Grading Grading,
    string Explanation,
    string? ScenarioId = null,
    decimal Weight = 1,
    CodeSample? Code = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] KnowledgeLevel? KnowledgeLevel = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] CrossCheck? CrossCheck = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] CaseLab? Lab = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] WritingTask? Writing = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] LineOrder? Order = null);
