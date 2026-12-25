using Microsoft.EntityFrameworkCore;

namespace LearnForge.Api.Services.Designs;

public sealed class DesignStore(AppDb db, ILogger<DesignStore> logger)
{
    public async Task<int?> LiveRevision(string packId) =>
        await db.Designs.Where(d => d.PackId == packId).MaxAsync(d => (int?)d.Revision);

    public async Task<Dictionary<string, int>> LiveRevisions(string[] packIds) =>
        await db.Designs.Where(d => packIds.Contains(d.PackId)).GroupBy(d => d.PackId)
            .Select(g => new { g.Key, Revision = g.Max(d => d.Revision) }).ToDictionaryAsync(g => g.Key, g => g.Revision);

    public async Task<CourseDesign?> Live(Pack pack)
    {
        var stored = await db.Designs.AsNoTracking().Where(d => d.PackId == pack.Id).OrderByDescending(d => d.Revision).FirstOrDefaultAsync();
        return stored is null ? null : Fit(Json.Read<CourseDesign>(stored.DesignJson), pack);
    }

    public async Task<Dictionary<string, DesignSummary>> Summaries()
    {
        var live = await db.Designs.AsNoTracking()
            .Where(d => d.Revision == db.Designs.Where(o => o.PackId == d.PackId).Max(o => o.Revision)).ToListAsync();
        return live.ToDictionary(d => d.PackId, d => DesignSummary.From(Json.Read<CourseDesign>(d.DesignJson)));
    }

    // Adds a design to the context; the caller saves. Returns the stored row, or null when nothing newer was offered.
    public async Task<PackDesign?> Add(CourseDesign design, string hash)
    {
        if (await LiveRevision(design.PackId) >= design.Revision) return null;
        var row = new PackDesign { PackId = design.PackId, Revision = design.Revision, DesignJson = Json.Write(design), Hash = hash };
        db.Designs.Add(row);
        return row;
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
