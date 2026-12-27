namespace LearnForge.Core;

// Explicit allowlist for learner-facing delivery. Private grading data is never serialized here.
public sealed record DeliveryQuestion(
    string Id,
    QuestionKind Kind,
    string Prompt,
    string[] ObjectiveIds,
    Option[] Options,
    Slot[] Slots,
    int SelectCount,
    bool Reuse,
    string? ScenarioId,
    decimal Weight,
    CodeSample? Code = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] CrossCheckView? CrossCheck = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] CaseLabView? Lab = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] WritingView? Writing = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] LineOrderView? Order = null)
{
    public static DeliveryQuestion From(Question q) => new(q.Id, q.Kind, q.Prompt, q.ObjectiveIds,
        q.Options, q.Slots, q.SelectCount, q.Reuse, q.ScenarioId, q.Weight, q.Code, CrossCheckView.From(q.CrossCheck),
        CaseLabView.From(q.Lab), WritingView.From(q.Writing), LineOrderView.From(q.Order));
}
