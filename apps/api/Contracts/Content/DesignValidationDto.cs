namespace LearnForge.Api.Contracts.Content;

public sealed record DesignValidationDto(
    bool Success,
    string Hash,
    Diagnostic[] Diagnostics,
    DesignSummary? Summary);
