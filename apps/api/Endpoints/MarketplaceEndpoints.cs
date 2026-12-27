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
            market.MapGet("", async (ClaimsPrincipal user, AppDb db, MarketplaceCatalog catalog, DesignStore designs) =>
                await Views(db, designs, UserId(user), catalog.Listings()));
            market.MapGet("/{packId}", async Task<Results<Ok<MarketplaceListingDto>, NotFound>> (string packId, ClaimsPrincipal user, AppDb db, MarketplaceCatalog catalog, DesignStore designs) =>
                catalog.Find(packId) is { } listing ? TypedResults.Ok((await Views(db, designs, UserId(user), [listing]))[0]) : TypedResults.NotFound());
            market.MapPost("/{packId}/install", async Task<Results<Ok<MarketplaceListingDto>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>>> (
                string packId, ClaimsPrincipal user, AppDb db, MarketplaceCatalog catalog, DesignStore designs) =>
            {
                if (catalog.Find(packId) is not { } listing) return TypedResults.NotFound(new ApiErrorResponse("This listing is not in the marketplace."));
                if (listing.Entry.Price is not null) return TypedResults.Conflict(new ApiErrorResponse("Paid listings can't be installed yet."));
                var p = listing.Pack;
                var installed = (await ReleaseCache.ActiveReleases(db, [p.Id])).SingleOrDefault()?.Version;
                var newer = installed is null || Version.Parse(installed) < Version.Parse(p.Version);
                if (ReleaseVersion.Problem(installed, p.Version) is { } problem) return TypedResults.Conflict(new ApiErrorResponse(problem));
                // A listing older than the installed release must not restyle it.
                var design = listing.Design is { } look && (newer || Version.Parse(installed!) == Version.Parse(p.Version)) ? await designs.Add(look, listing.DesignHash!) : null;
                if (!newer && design is null)
                    return TypedResults.Conflict(new ApiErrorResponse("This version, or a newer one, is already installed."));
                if (newer)
                {
                    var release = new PackRelease { PackId = p.Id, Version = p.Version, ContentJson = Json.Write(p), Hash = listing.Hash };
                    db.Packs.Add(release);
                    db.Audit.Add(new() { ActorId = UserId(user), Action = "pack.installed", ResourceId = release.Id });
                }
                if (design is not null) db.Audit.Add(new() { ActorId = UserId(user), Action = "design.installed", ResourceId = design.Id });
                // One save, so the release and its design arrive together.
                await db.SaveChangesAsync();
                return TypedResults.Ok((await Views(db, designs, UserId(user), [listing]))[0]);
            }).RequireAuthorization(policy => policy.RequireRole("Publisher"));
            market.MapPut("/{packId}/rating", async Task<Results<Ok<MarketplaceListingDto>, NotFound<ApiErrorResponse>>> (
                string packId, RatingRequest request, ClaimsPrincipal user, AppDb db, MarketplaceCatalog catalog, DesignStore designs) =>
            {
                if (catalog.Find(packId) is not { } listing) return TypedResults.NotFound(new ApiErrorResponse("This listing is not in the marketplace."));
                if (!await db.Packs.AnyAsync(r => r.PackId == packId)) return TypedResults.NotFound(new ApiErrorResponse("Install this pack before rating it."));
                var id = UserId(user);
                var rating = await db.Ratings.FindAsync(id, packId);
                if (rating is null) db.Ratings.Add(rating = new PackRating { UserId = id, PackId = packId });
                rating.Stars = request.Stars;
                rating.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return TypedResults.Ok((await Views(db, designs, id, [listing]))[0]);
            });
        }
    }

    private static async Task<MarketplaceListingDto[]> Views(AppDb db, DesignStore designs, string userId, MarketplaceListing[] listings)
    {
        var ids = listings.Select(l => l.Pack.Id).ToArray();
        var installed = (await ReleaseCache.ActiveReleases(db, ids)).ToDictionary(r => r.PackId, r => r.Version);
        var revisions = await designs.LiveRevisions(ids);
        var ratings = (await db.Ratings.Where(r => ids.Contains(r.PackId)).Select(r => new { r.PackId, r.UserId, r.Stars }).ToListAsync())
            .GroupBy(r => r.PackId).ToDictionary(g => g.Key, g => g.ToArray());
        return listings.Select(listing =>
        {
            var p = listing.Pack;
            var current = installed.GetValueOrDefault(p.Id);
            var state = current is null ? ListingInstallState.Available
                : (Version.Parse(current) < Version.Parse(p.Version) && ReleaseVersion.Problem(current, p.Version) is null)
                    || (Version.Parse(current) == Version.Parse(p.Version) && listing.Design is { } look && DesignStore.CanFollow(revisions.GetValueOrDefault(p.Id), look.Revision))
                    ? ListingInstallState.UpdateAvailable : ListingInstallState.Installed;
            var rated = ratings.GetValueOrDefault(p.Id) ?? [];
            var summary = new RatingSummaryDto(rated.Length == 0 ? 0 : Math.Round(rated.Average(r => r.Stars), 1), rated.Length);
            return new MarketplaceListingDto(p.Id, p.Title, p.Description, p.Version, listing.Entry.Publisher, listing.Entry.Category,
                listing.Entry.Status, listing.Entry.Price, p.License, p.Lessons.Length, p.Questions.Length, p.AvailableObjectives().Length, p.Profile,
                p.Features, p.AvailableObjectives().Select(o => o.Title).ToArray(), state, current, summary,
                rated.FirstOrDefault(r => r.UserId == userId)?.Stars, listing.Design is null ? null : DesignSummary.From(listing.Design));
        }).ToArray();
    }
}
