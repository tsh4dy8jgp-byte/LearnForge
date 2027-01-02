namespace Labs.Engine;

/// <summary>
/// A code sample must produce the expected output or the specified compiler diagnostic.
/// Before and After complete a sample that is not a program. Probe runs after imports, before the example. Fragment gives the reason why nothing was run.
/// </summary>
public sealed record CodeEvidence(
    string? Prints = null,
    string? Error = null,
    string? Before = null,
    string? After = null,
    string? Fragment = null,
    string? Probe = null,
    bool Docker = false);
