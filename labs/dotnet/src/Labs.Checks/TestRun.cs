namespace Labs.Checks;

/// <summary>One test that a suite has run.</summary>
public sealed record TestRun(string Name, TestOutcome Outcome, string? Message);
