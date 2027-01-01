namespace Labs.Engine;

public sealed record RunOutcome(
    int ExitCode,
    bool TimedOut,
    string Output,
    string Errors);
