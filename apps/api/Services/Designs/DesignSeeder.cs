using Microsoft.EntityFrameworkCore;

namespace LearnForge.Api.Services.Designs;

// Publishes *.design.json files found beside packs. Always lenient: a bad design is logged and never stops the API or its pack.
public static class DesignSeeder
{
    public const string Suffix = ".design.json";

    public static bool IsDesign(string path) => path.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase);

    public static async Task<int> SeedAsync(AppDb db, DesignStore designs, ReleaseCache releases, IEnumerable<string> files, ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var added = 0;
        // Save one at a time, so a later file for the same pack is compared with the earlier one.
        foreach (var path in files)
        {
            DesignCompilation compiled;
            try
            {
                compiled = new FileInfo(path).Length > DesignEngine.MaxSourceBytes + 3
                    ? new(null, [new("LF120", "$", "A design exceeds 200 KB.")], "")
                    : DesignEngine.Compile(await File.ReadAllTextAsync(path, cancellationToken));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning("Could not read design file {Path}: {Type}", path, e.GetType().Name);
                continue;
            }
            var problems = compiled.Diagnostics;
            if (compiled.Success)
                problems = await releases.Latest(db, compiled.Design!.PackId) is { } release
                    ? DesignEngine.ValidateFor(compiled.Design, release.Pack)
                    : [new("LF120", "packId", $"Pack '{compiled.Design.PackId}' is not installed.")];
            if (problems.Length > 0)
            {
                logger.LogWarning("Skipped invalid design file {Path}: {Diagnostics}", path,
                    string.Join("; ", problems.Take(10).Select(d => $"{d.Code} {d.Path}: {d.Message}")));
                continue;
            }
            var design = compiled.Design!;
            var stored = await db.Designs.Where(d => d.PackId == design.PackId && d.Revision == design.Revision).Select(d => d.Hash).FirstOrDefaultAsync(cancellationToken);
            if (stored is not null && stored != compiled.Hash)
                logger.LogWarning("Design {PackId} revision {Revision} in {Path} differs from the stored one and was not applied. Raise its revision.", design.PackId, design.Revision, path);
            if (await designs.Add(design, compiled.Hash) is null) continue;
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Published design {PackId} revision {Revision} from {Path}.", design.PackId, design.Revision, path);
            added++;
        }
        return added;
    }
}
