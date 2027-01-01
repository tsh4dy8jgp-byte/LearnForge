namespace Labs.Engine;

/// <summary>Asks for one sentence on why a step works. The model is for comparison; nobody grades the sentence.</summary>
public sealed record StepReason(
    string Question,
    string Model);
