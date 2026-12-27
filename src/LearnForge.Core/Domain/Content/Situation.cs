namespace LearnForge.Core;

public sealed record Situation(
    string Id,
    string Title,
    string When,
    Dictionary<string, string> Expected);
