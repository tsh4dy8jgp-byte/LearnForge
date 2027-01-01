namespace Labs.Engine;

/// <summary>
/// What is true about a code sample: it prints something, fails with a compiler error, or only has to compile.
/// Before and After complete a sample that is not a program. Fragment gives the reason why nothing was run.
/// </summary>
public sealed record CodeEvidence(
    string? Prints = null,
    string? Error = null,
    bool Compiles = false,
    string? Before = null,
    string? After = null,
    string? Fragment = null);
