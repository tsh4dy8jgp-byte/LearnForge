namespace LearnForge.Api.Contracts.Marketplace;

public sealed record RatingExportDto(string PackId, int Stars, DateTime UpdatedAt);
