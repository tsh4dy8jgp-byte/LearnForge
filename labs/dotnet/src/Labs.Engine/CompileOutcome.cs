namespace Labs.Engine;

/// <summary>Assembly is null when the code does not compile. Every error is the compiler's own text, with file and line.</summary>
public sealed record CompileOutcome(
    string? Assembly,
    CompileError[] Errors);
