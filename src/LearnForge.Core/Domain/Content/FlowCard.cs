namespace LearnForge.Core;

// What a person sees on their screen at this step.
public sealed record FlowCard(
    string Title,
    string Text,
    string Status);
