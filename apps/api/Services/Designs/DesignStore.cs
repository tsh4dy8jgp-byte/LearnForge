using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace LearnForge.Api.Services.Designs;

public sealed class DesignStore(AppDb db, ILogger<DesignStore> logger)
{
    public const int MaxRevisionStep = 1000;

    // Revisions only go up, so one near the largest number would shut out every later design. A limited step always leaves room.
    public static bool CanFollow(int? live, int revision) => revision > (live ?? 0) && revision <= (live ?? 0) + (long)MaxRevisionStep;

    public async Task<int?> LiveRevision(string packId) =>
        await db.Designs.Where(d => d.PackId == packId).MaxAsync(d => (int?)d.Revision);

    public async Task<Dictionary<string, int>> LiveRevisions(string[] packIds) =>
        await db.Designs.Where(d => packIds.Contains(d.PackId)).GroupBy(d => d.PackId)
            .Select(g => new { g.Key, Revision = g.Max(d => d.Revision) }).ToDictionaryAsync(g => g.Key, g => g.Revision);

    public async Task<CourseDesign?> Live(Pack pack)
    {
        var stored = await db.Designs.AsNoTracking().Where(d => d.PackId == pack.Id).OrderByDescending(d => d.Revision).FirstOrDefaultAsync();
        return stored is not null && Read(stored) is { } design ? Fit(design, pack) : null;
    }

    public async Task<Dictionary<string, DesignSummary>> Summaries()
    {
        var live = await db.Designs.AsNoTracking()
            .Where(d => d.Revision == db.Designs.Where(o => o.PackId == d.PackId).Max(o => o.Revision)).ToListAsync();
        var summaries = new Dictionary<string, DesignSummary>();
        foreach (var stored in live)
            if (Read(stored) is { } design) summaries[stored.PackId] = DesignSummary.From(design);
        return summaries;
    }

    // Adds a design to the context; the caller saves. Returns the stored row, or null when its revision cannot follow the live one.
    public async Task<PackDesign?> Add(CourseDesign design, string hash)
    {
        var live = await LiveRevision(design.PackId);
        if (!CanFollow(live, design.Revision))
        {
            if (design.Revision > (live ?? 0))
                logger.LogWarning("Design {PackId} revision {Revision} was not applied: it is more than {Step} above the live revision {Live}.",
                    design.PackId, design.Revision, MaxRevisionStep, live ?? 0);
            return null;
        }
        var row = new PackDesign { PackId = design.PackId, Revision = design.Revision, DesignJson = Json.Write(design), Hash = hash };
        db.Designs.Add(row);
        return row;
    }

    // A newer build can store fields or values this one does not know. The pack then keeps the site's look, and every other course is unaffected.
    private CourseDesign? Read(PackDesign stored)
    {
        try { return Json.Read<CourseDesign>(stored.DesignJson); }
        catch (JsonException e)
        {
            logger.LogWarning("Design {PackId} revision {Revision} cannot be read by this build and is not served: {Problem}", stored.PackId, stored.Revision, e.Message);
            return null;
        }
    }

    // A later release can remove a stop the map names. The colours still apply; the web app then draws a simple map.
    private CourseDesign Fit(CourseDesign design, Pack pack)
    {
        if (design.Map is null && design.Tree is null && design.Blocks is null || DesignEngine.ValidateFor(design, pack) is not { Length: > 0 } problems) return design;
        logger.LogWarning("Design {PackId} revision {Revision} no longer matches release {Version}, so its map, tree and blocks are not served: {Problem}",
            design.PackId, design.Revision, pack.Version, problems[0].Message);
        return design with { Map = null, Tree = null, Blocks = null };
    }
}
