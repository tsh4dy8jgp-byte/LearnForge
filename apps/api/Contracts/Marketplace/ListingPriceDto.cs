namespace LearnForge.Api.Contracts.Marketplace;

// A listing without a price is free. Paid listings are shown but cannot be installed until purchasing exists.
public sealed record ListingPriceDto(decimal Amount, string Currency, ListingBilling Billing);
