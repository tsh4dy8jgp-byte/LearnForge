using System.Text.Json.Serialization;

namespace LearnForge.Core;

// A table block carries Rows: the first row is the header, the rest are body rows of plain text. Text is then an optional
// note shown under the table. Rows is omitted from JSON when null, so earlier releases serialize exactly as before.
public sealed record ContentBlock(
    ContentBlockKind Kind,
    string Text,
    string? Title = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[][]? Rows = null,
    // A question block shows this question, and a recall block this flashcard. Text is then an optional introduction.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? QuestionId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CardId = null,
    // Each of these belongs to the block kind of the same name.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LessonWalk? Walk = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LessonFlow? Flow = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LessonBeside? Beside = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LessonTimeline? Timeline = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LessonLevels? Levels = null,
    // Only on code blocks: what to show instead of the code.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PlainView? Plain = null)
{
    // Questions that ask for a prediction inside a walk or a flow. Cases may share one.
    public IEnumerable<string> Predictions() => (Walk?.Cases.SelectMany(c => c.Steps).Select(s => s.QuestionId) ?? [])
        .Concat(Flow?.Cases.SelectMany(c => c.Steps).Select(s => s.QuestionId) ?? []).OfType<string>().Distinct();

    // The readable text of the step-by-step kinds, for search.
    public IEnumerable<string> Passages() => (Walk?.Cases.SelectMany(c => c.Steps).Select(s => $"{s.Title}: {s.Text}") ?? [])
        .Concat(Flow?.Cases.SelectMany(c => c.Steps).Select(s => $"{s.Title}: {s.Text}") ?? [])
        .Concat(Beside?.Parts.Select(p => p.Title is null ? p.Text : $"{p.Title}: {p.Text}") ?? [])
        .Concat(Timeline?.Asks.Select(a => $"{a.Title} {a.Answer}") ?? [])
        .Concat(Levels?.Options.SelectMany(o => o.Cells.Select(c => $"{o.Title}, {c.Title}: {c.Text}")) ?? []).Distinct();
}
