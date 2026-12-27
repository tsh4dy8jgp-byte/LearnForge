namespace LearnForge.Core;

// One request and what happens to it.
public sealed record OpeningRequest(
    string Title,
    string Text,
    OpeningTone Tone);
