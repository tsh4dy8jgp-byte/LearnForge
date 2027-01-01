namespace Labs.Engine;

/// <summary>A problem to show to the learner as one sentence, without a stack trace.</summary>
public sealed class LabException(string message) : Exception(message);
