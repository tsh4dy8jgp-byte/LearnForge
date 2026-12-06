using System.Security.Claims;
using LearnForge.Api.Contracts.Marketplace;
using LearnForge.Api.Services.Marketplace;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using static LearnForge.Api.Services.Identity.AccountIdentity;

namespace LearnForge.Api.Endpoints;

// Browsing and rating are open to every signed-in learner. Installing publishes a listing's pack for the whole site, so it
// needs the Publisher role and goes through ContentEngine exactly like a Content Studio publish.
public static class MarketplaceEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapMarketplace()
        {
            var market = app.MapGroup("/api/marketplace").RequireAuthorization();
            market.MapGet("", async (ClaimsPrincipal user, AppDb db, MarketplaceCatalog catalog) =>
                await Views(db, UserId(user), catalog.Listings()));
            market.MapGet("/{packId}", async Task<Results<Ok<MarketplaceListingDto>, NotFound>> (string packId, ClaimsPrincipal user, AppDb db, MarketplaceCatalog catalog) =>
                catalog.Find(packId) is { } listing ? TypedResults.Ok((await Views(db, UserId(user), [listing]))[0]) : TypedResults.NotFound());
            market.MapPost("/{packId}/install", async Task<Results<Ok<MarketplaceListingDto>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>>> (
                string packId, ClaimsPrincipal user, AppDb db, MarketplaceCatalog catalog) =>
            {
                if (catalog.Find(packId) is not { } listing) return TypedResults.NotFound(new ApiErrorResponse("This listing is not in the marketplace."));
                if (listing.Entry.Price is not null) return TypedResults.Conflict(new ApiErrorResponse("Paid listings can't be installed yet."));
                var p = listing.Pack;
                var installed = Newest(await db.Packs.Where(r => r.PackId == p.Id).Select(r => r.Version).ToListAsync());
                if (installed is not null && Version.Parse(installed) >= Version.Parse(p.Version))
                    return TypedResults.Conflict(new ApiErrorResponse("This version, or a newer one, is already installed."));
                var release = new PackRelease { PackId = p.Id, Version = p.Version, ContentJson = Json.Write(p), Hash = listing.Hash };
                db.Packs.Add(release);
                db.Audit.Add(new() { ActorId = UserId(user), Action = "pack.installed", ResourceId = release.Id });
                await db.SaveChangesAsync();
                return TypedResults.Ok((await Views(db, UserId(user), [listing]))[0]);
            }).RequireAuthorization(policy => policy.RequireRole("Publisher"));
            market.MapPut("/{packId}/rating", async Task<Results<Ok<MarketplaceListingDto>, NotFound<ApiErrorResponse>>> (
                string packId, RatingRequest request, ClaimsPrincipal user, AppDb db, MarketplaceCatalog catalog) =>
            {
                if (catalog.Find(packId) is not { } listing) return TypedResults.NotFound(new ApiErrorResponse("This listing is not in the marketplace."));
                if (!await db.Packs.AnyAsync(r => r.PackId == packId)) return TypedResults.NotFound(new ApiErrorResponse("Install this pack before rating it."));
                var id = UserId(user);
                var rating = await db.Ratings.FindAsync(id, packId);
                if (rating is null) db.Ratings.Add(rating = new PackRating { UserId = id, PackId = packId });
                rating.Stars = request.Stars;
                rating.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return TypedResults.Ok((await Views(db, id, [listing]))[0]);
            });
        }
    }

    private static string? Newest(IEnumerable<string> versions) => versions.OrderByDescending(Version.Parse).FirstOrDefault();

    private static async Task<MarketplaceListingDto[]> Views(AppDb db, string userId, MarketplaceListing[] listings)
    {
        var ids = listings.Select(l => l.Pack.Id).ToArray();
        var installed = (await db.Packs.Where(r => ids.Contains(r.PackId)).Select(r => new { r.PackId, r.Version }).ToListAsync())
            .GroupBy(r => r.PackId).ToDictionary(g => g.Key, g => Newest(g.Select(r => r.Version))!);
        var ratings = (await db.Ratings.Where(r => ids.Contains(r.PackId)).Select(r => new { r.PackId, r.UserId, r.Stars }).ToListAsync())
            .GroupBy(r => r.PackId).ToDictionary(g => g.Key, g => g.ToArray());
        return listings.Select(listing =>
        {
            var p = listing.Pack;
            var current = installed.GetValueOrDefault(p.Id);
            var state = current is null ? ListingInstallState.Available
                : Version.Parse(current) < Version.Parse(p.Version) ? ListingInstallState.UpdateAvailable : ListingInstallState.Installed;
            var rated = ratings.GetValueOrDefault(p.Id) ?? [];
            var summary = new RatingSummaryDto(rated.Length == 0 ? 0 : Math.Round(rated.Average(r => r.Stars), 1), rated.Length);
            return new MarketplaceListingDto(p.Id, p.Title, p.Description, p.Version, listing.Entry.Publisher, listing.Entry.Category,
                listing.Entry.Status, listing.Entry.Price, p.License, p.Lessons.Length, p.Questions.Length, p.Objectives.Length, p.Profile,
                p.Features, p.Objectives.Select(o => o.Title).ToArray(), state, current, summary,
                rated.FirstOrDefault(r => r.UserId == userId)?.Stars);
        }).ToArray();
    }
}
