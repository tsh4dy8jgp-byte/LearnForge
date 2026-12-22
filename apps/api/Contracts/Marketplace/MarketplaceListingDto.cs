namespace LearnForge.Api.Contracts.Marketplace;

public sealed record MarketplaceListingDto(
    string PackId,
    string Title,
    string Description,
    string Version,
    string Publisher,
    string Category,
    ListingStatus Status,
    ListingPriceDto? Price,
    string License,
    int LessonCount,
    int QuestionCount,
    int ObjectiveCount,
    ProductProfile Profile,
    PackCapabilities Capabilities,
    string[] Objectives,
    ListingInstallState State,
    string? InstalledVersion,
    RatingSummaryDto Rating,
    int? MyRating,
    DesignSummary? Design = null);
