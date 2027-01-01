namespace Labs.Engine;

public sealed record Exam(
    string Name,
    ExamDefinition Definition,
    IReadOnlyList<Lab> Tasks);
