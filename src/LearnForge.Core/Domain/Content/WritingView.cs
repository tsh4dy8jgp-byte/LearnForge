namespace LearnForge.Core;

// What a learner may see before an answer is graded. Strokes are deliberately absent.
public sealed record WritingView(
    string Language,
    string? Reading,
    string? Character)
{
    public static WritingView? From(WritingTask? task) =>
        task is null ? null : new(task.Language, task.Reading, task.ShowCharacter ? task.Character : null);
}
