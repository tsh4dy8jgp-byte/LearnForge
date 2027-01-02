namespace Labs.Engine;

/// <summary>The learner's tests in Files must pass against the correct Subject and fail against every broken version.</summary>
public sealed record TestsCheck(
    string[] Files,
    string Subject,
    BrokenVersion[] Broken);
