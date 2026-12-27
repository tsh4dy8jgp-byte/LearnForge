using System.Text.Json.Serialization;

namespace LearnForge.Core;

// One part from each skill, run against several situations. Like Dropdown, it reuses Slots, Answer.Slots and Grading.Matches.
// Nothing is executed: the author supplies the result of every combination and the server looks up the learner's row.
public sealed record CrossCheck(
    CrossCheckPart[] Parts,
    string[] Columns,
    Situation[] Situations,
    Outcome[] Outcomes,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Minutes = null);
