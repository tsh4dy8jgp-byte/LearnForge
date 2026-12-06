using LearnForge.Api.Contracts.Marketplace;

namespace LearnForge.Api.Services.Marketplace;

// One listing in marketplace/index.json. The pack's own title, version and contents come from compiling File.
public sealed record MarketplaceEntry(string File, string Publisher, string Category, ListingStatus Status, ListingPriceDto? Price = null);
