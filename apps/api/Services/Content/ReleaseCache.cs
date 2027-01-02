using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LearnForge.Api.Services.Content;

// Pack releases are immutable, so a deserialized release never needs invalidation. Only the
// "which release is latest" lookup reads the database, which keeps multiple replicas consistent.
public sealed class ReleaseCache(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<ReleaseCache> logger) : IDisposable
{
    private readonly MemoryCache cache = new(new MemoryCacheOptions { SizeLimit = configuration.GetValue("ReleaseCache:Capacity", 64) });
    private readonly Lock gate = new();

    // Null when this build cannot read the release, for example because a newer build stored it.
    public Task<ReleaseView?> Get(string releaseId)
    {
        if (cache.TryGetValue(releaseId, out Lazy<Task<ReleaseView?>>? entry)) return entry!.Value;
        lock (gate)
        {
            // One Lazy per release: concurrent misses share a single load.
            if (!cache.TryGetValue(releaseId, out entry))
            {
                entry = new Lazy<Task<ReleaseView?>>(() => Load(releaseId));
                cache.Set(releaseId, entry, new MemoryCacheEntryOptions { Size = 1, SlidingExpiration = TimeSpan.FromHours(6) });
            }
        }
        return entry!.Value;
    }

    public async Task<ReleaseView?> Latest(AppDb db, string packId) => (await Latest(db, [packId])).SingleOrDefault();

    // The newest release of each pack that this build can read, most recently published first. A pack without one counts as not installed.
    public async Task<ReleaseView[]> Latest(AppDb db, string[]? packIds = null)
    {
        var latest = new List<(ReleaseMetadata Release, ReleaseView View)>();
        foreach (var versions in await Versions(db, packIds))
            foreach (var release in versions)
                if (await Get(release.Id) is { } view)
                {
                    latest.Add((release, view));
                    break;
                }
        return latest.OrderByDescending(l => l.Release.PublishedAt).ThenBy(l => l.Release.Id, StringComparer.Ordinal).Select(l => l.View).ToArray();
    }

    // The newest stored release of each pack, whether or not this build can read it. Use it to compare versions.
    internal static async Task<ReleaseMetadata[]> ActiveReleases(AppDb db, string[]? packIds = null) =>
        (await Versions(db, packIds)).Select(versions => versions[0]).ToArray();

    // Every pack's releases, newest first. The compiler accepts only numeric versions, so any other kind comes from a newer build.
    private static async Task<ReleaseMetadata[][]> Versions(AppDb db, string[]? packIds)
    {
        var query = packIds is null ? db.Packs.AsQueryable() : db.Packs.Where(p => packIds.Contains(p.PackId));
        var releases = await query.Select(p => new ReleaseMetadata(p.Id, p.PackId, p.Version, p.PublishedAt)).ToArrayAsync();
        return releases.Where(p => Version.TryParse(p.Version, out _)).GroupBy(p => p.PackId)
            .Select(versions => versions.OrderByDescending(p => Version.Parse(p.Version))
                .ThenByDescending(p => p.PublishedAt).ThenBy(p => p.Id, StringComparer.Ordinal).ToArray())
            .ToArray();
    }

    private async Task<ReleaseView?> Load(string releaseId)
    {
        try
        {
            // Loads run outside the caller's request scope because other requests may await the same task.
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var release = await db.Packs.AsNoTracking().SingleAsync(p => p.Id == releaseId);
            Pack pack;
            try { pack = Json.Read<Pack>(release.ContentJson); }
            catch (JsonException e)
            {
                // Releases are immutable, so this result is kept like any other: one warning, not one per request.
                logger.LogWarning("Release {PackId}@{Version} cannot be read by this build and is not served: {Problem}", release.PackId, release.Version, e.Message);
                return null;
            }
            return new ReleaseView(release.Id, pack, pack.Lessons.ToDictionary(l => l.Id, l => ContentHash.Of(l)));
        }
        catch
        {
            cache.Remove(releaseId); // Never keep a failed load; the next request retries.
            throw;
        }
    }

    public void Dispose() => cache.Dispose();
}
