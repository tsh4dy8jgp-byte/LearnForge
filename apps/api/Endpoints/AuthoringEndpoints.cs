using System.Security.Claims;
using System.Text.Json;
using System.Text;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static LearnForge.Api.Services.Identity.AccountIdentity;

namespace LearnForge.Api.Endpoints;

public static class AuthoringEndpoints
{
    // A JSON escape can use six bytes for one decoded byte. Leave room for the title and revision.
    private const int MaxDraftRequestBytes = ContentEngine.MaxSourceBytes * 6 + 4096;

    extension(IEndpointRouteBuilder app)
    {
        public void MapAuthoring()
        {
            var authoring = app.MapGroup("/api/authoring").RequireAuthorization(policy => policy.RequireRole("Publisher"));
            authoring.MapGet("/starters/{profile}", (string profile) =>
            {
                if (!Enum.TryParse<ProductProfile>(profile, true, out var parsed) || !Enum.IsDefined(parsed))
                    throw new DomainError(400, "Unknown starter profile.");
                return PackStarter.Create(parsed);
            });
            authoring.MapGet("/drafts", async (AppDb db, ClaimsPrincipal user) =>
                await db.Drafts.AsNoTracking().Where(d => d.OwnerId == UserId(user)).OrderByDescending(d => d.UpdatedAt)
                    .Select(d => new DraftSummaryDto(d.Id, d.Title, d.Revision, d.UpdatedAt)).ToArrayAsync());
            authoring.MapGet("/drafts/{id}", async (string id, AppDb db, ClaimsPrincipal user) =>
                DraftDto.From(await FindDraft(id, db, UserId(user))));
            authoring.MapPost("/drafts", async (DraftSaveRequest request, AppDb db, ClaimsPrincipal user, TimeProvider clock) =>
            {
                CheckDraft(request);
                if (request.Revision != 0) throw new DomainError(400, "New drafts must start at revision zero.");
                var draft = new AuthoringDraft { OwnerId = UserId(user), Title = request.Title.Trim(), Source = request.Source,
                    UpdatedAt = clock.GetUtcNow().UtcDateTime };
                db.Drafts.Add(draft);
                await db.SaveChangesAsync();
                return DraftDto.From(draft);
            }).WithMetadata(new RequestSizeLimitAttribute(MaxDraftRequestBytes));
            authoring.MapPut("/drafts/{id}", async (string id, DraftSaveRequest request, AppDb db, ClaimsPrincipal user, TimeProvider clock) =>
            {
                CheckDraft(request);
                var draft = await FindDraft(id, db, UserId(user));
                if (draft.Revision != request.Revision) throw new DomainError(409, "This draft changed in another window. Reload it or save your work as a copy.");
                draft.Title = request.Title.Trim(); draft.Source = request.Source;
                draft.Revision++; draft.UpdatedAt = clock.GetUtcNow().UtcDateTime;
                await db.SaveChangesAsync();
                return DraftDto.From(draft);
            }).WithMetadata(new RequestSizeLimitAttribute(MaxDraftRequestBytes));
            authoring.MapPost("/preview", (JsonElement source) =>
            {
                var result = ContentEngine.Compile(source.GetRawText());
                var pack = result.Success ? result.Pack : null;
                return new AuthoringPreviewDto(result.Success, result.Hash, result.Diagnostics,
                    pack is null ? null : CourseCatalogDto.From(pack),
                    pack?.Questions.Select(DeliveryQuestion.From).ToArray() ?? [], pack?.Scenarios ?? [],
                    pack is null ? [] : ContentLinter.Lint(pack));
            });
            authoring.MapPost("/validate", (JsonElement source) => Validation(ContentEngine.Compile(source.GetRawText())));
            authoring.MapPost("/publish", async (JsonElement source, AppDb db, ClaimsPrincipal user) =>
            {
                var result = ContentEngine.Compile(source.GetRawText());
                if (!result.Success) return Results.BadRequest(new ApiErrorResponse("Content validation failed."));
                var p = result.Pack!;
                if (await db.Packs.AnyAsync(r => r.PackId == p.Id && r.Version == p.Version)) return Results.Conflict(new ApiErrorResponse("This release already exists. Publish a new version."));
                var live = (await ReleaseCache.ActiveReleases(db, [p.Id])).SingleOrDefault()?.Version;
                if (ReleaseVersion.Problem(live, p.Version) is { } problem) return Results.Conflict(new ApiErrorResponse(problem));
                var release = new PackRelease { PackId = p.Id, Version = p.Version, ContentJson = Json.Write(p), Hash = result.Hash };
                db.Packs.Add(release); db.Audit.Add(new() { ActorId = UserId(user), Action = "pack.published", ResourceId = release.Id }); await db.SaveChangesAsync();
                return Results.Ok(new PublishResponseDto(p.Id, p.Version));
            });
            authoring.MapPost("/designs/validate", async (JsonElement source, AppDb db, ReleaseCache releases) =>
            {
                var result = await CompileDesign(source, db, releases);
                return new DesignValidationDto(result.Success, result.Hash, result.Diagnostics, result.Success ? DesignSummary.From(result.Design!) : null);
            });
            authoring.MapPost("/designs/publish", async Task<Results<Ok<DesignPublishedDto>, BadRequest<DesignValidationDto>, Conflict<ApiErrorResponse>>> (
                JsonElement source, AppDb db, ReleaseCache releases, DesignStore designs, ClaimsPrincipal user) =>
            {
                var result = await CompileDesign(source, db, releases);
                if (!result.Success) return TypedResults.BadRequest(new DesignValidationDto(false, result.Hash, result.Diagnostics, null));
                var design = result.Design!;
                if (await designs.Add(design, result.Hash) is not { } row)
                {
                    long live = await designs.LiveRevision(design.PackId) ?? 0;
                    return TypedResults.Conflict(new ApiErrorResponse($"Use a revision from {live + 1} to {live + DesignStore.MaxRevisionStep}."));
                }
                db.Audit.Add(new() { ActorId = UserId(user), Action = "design.published", ResourceId = row.Id });
                await db.SaveChangesAsync();
                return TypedResults.Ok(new DesignPublishedDto(design.PackId, design.Revision));
            });
        }
    }

    // A design is checked against the installed release, because it names that release's lines and stops.
    private static async Task<DesignCompilation> CompileDesign(JsonElement source, AppDb db, ReleaseCache releases)
    {
        var result = DesignEngine.Compile(source.GetRawText());
        if (!result.Success) return result;
        return result with
        {
            Diagnostics = await releases.Latest(db, result.Design!.PackId) is { } release
                ? DesignEngine.ValidateFor(result.Design, release.Pack)
                : [new("LF120", "packId", "Install or publish this pack before its design.")]
        };
    }

    internal static ValidationResponseDto Validation(Compilation result) =>
        new(result.Success, result.Hash, result.Diagnostics, result.Pack?.Questions.Length, result.Pack?.Lessons.Length,
            result.Success ? ContentLinter.Lint(result.Pack!) : []);

    private static async Task<AuthoringDraft> FindDraft(string id, AppDb db, string owner) =>
        await db.Drafts.SingleOrDefaultAsync(d => d.Id == id && d.OwnerId == owner)
            ?? throw new DomainError(404, "Draft not found.");

    private static void CheckDraft(DraftSaveRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title)) throw new DomainError(400, "Give the draft a title.");
        if (Encoding.UTF8.GetByteCount(request.Source) > ContentEngine.MaxSourceBytes)
            throw new DomainError(400, "Draft source exceeds 5 MB.");
    }
}
