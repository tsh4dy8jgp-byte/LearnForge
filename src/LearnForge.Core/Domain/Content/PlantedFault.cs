namespace LearnForge.Core;

// Outcomes maps an input to what the broken version returns; inputs it handles correctly are left out.
public sealed record PlantedFault(
    string Id,
    string Title,
    string Feedback,
    Dictionary<string, string> Outcomes);
