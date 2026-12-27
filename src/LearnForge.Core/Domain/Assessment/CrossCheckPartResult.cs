namespace LearnForge.Core;

public sealed record CrossCheckPartResult(
    string SlotId,
    bool Held,
    string Feedback);
