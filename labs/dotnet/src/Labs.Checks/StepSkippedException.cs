namespace Labs.Checks;

/// <summary>A step cannot run on this computer. It is never counted as passed.</summary>
public sealed class StepSkippedException(string reason) : Exception(reason);
