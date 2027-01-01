namespace Labs.Engine;

/// <summary>A change that breaks the correct version. The clue tells the learner what escaped, without the input that shows it.</summary>
public sealed record BrokenVersion(
    string Find,
    string Replace,
    string Clue);
