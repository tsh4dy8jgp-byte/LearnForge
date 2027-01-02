namespace LearnForge.Core;

// A setting the reader can change to see what each level does.
public sealed record LessonLevels(
    string Label,
    LevelOption[] Options);
