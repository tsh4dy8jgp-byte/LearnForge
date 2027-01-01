namespace Labs.Engine;

/// <summary>The contents of an exam.json file. Each task is a folder next to it, built like a lab.</summary>
public sealed record ExamDefinition(
    string Title,
    int Minutes,
    string[] Tasks);
