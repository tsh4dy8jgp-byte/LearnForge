namespace LearnForge.Api.Contracts.Marketplace;

// Ratings come only from this site's learners, for packs installed here.
public sealed record RatingSummaryDto(double Average, int Count);
