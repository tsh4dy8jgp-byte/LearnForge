namespace Labs.Engine;

/// <summary>A typical mistake in the solution. "verify" proves that the step fails and that its message contains Says.</summary>
public sealed record PlantedMistake(
    int Step,
    string File,
    string Find,
    string Replace,
    string Says);
