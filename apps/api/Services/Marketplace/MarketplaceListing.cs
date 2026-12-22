namespace LearnForge.Api.Services.Marketplace;

// A listing whose pack file compiled. Hash matches what publishing the same source would store.
public sealed record MarketplaceListing(MarketplaceEntry Entry, Pack Pack, string Hash,
    CourseDesign? Design = null, string? DesignHash = null);
