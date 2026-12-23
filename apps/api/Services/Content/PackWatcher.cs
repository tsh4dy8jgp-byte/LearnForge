using Microsoft.EntityFrameworkCore;

namespace LearnForge.Api.Services.Content;

// When Content:WatchSeconds is positive, polls the pack directories so a new pack file or version is published without a restart.
// A file is read only after it stays unchanged for a whole interval, which skips half-written files. Invalid files are
// logged once per change and never stop the API. Deleting a file changes nothing: published releases are immutable.
public sealed class PackWatcher(IServiceScopeFactory scopes, IConfiguration configuration, IHostEnvironment environment,
    SeededPackFiles seeded, ILogger<PackWatcher> logger) : BackgroundService
{
    private readonly Dictionary<string, PackFileStamp> processed = new(StringComparer.Ordinal);
    private readonly HashSet<string> missing = new(StringComparer.Ordinal);
    private Dictionary<string, PackFileStamp> previous = new(StringComparer.Ordinal);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Read at run time rather than at registration, so every configuration source (including test hosts) applies.
        var seconds = configuration.GetValue("Content:WatchSeconds", 0);
        if (seconds <= 0 || seeded.Stamps is null) return;
        seconds = Math.Min(seconds, 3600);
        // Start from what seeding read, not from a scan: this runs in the background, and files may have been saved since.
        foreach (var (path, stamp) in seeded.Stamps) processed[path] = stamp;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(seconds));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { await Tick(stoppingToken); }
            catch (Exception e) when (e is not OperationCanceledException) { logger.LogError("Pack directory scan failed: {Type}", e.GetType().Name); }
        }
    }

    private async Task Tick(CancellationToken stoppingToken)
    {
        var current = Scan();
        var ready = current.Where(f => (!processed.TryGetValue(f.Key, out var done) || done != f.Value)
            && previous.TryGetValue(f.Key, out var before) && before == f.Value).Select(f => f.Key).ToArray();
        previous = current;
        if (ready.Length == 0) return;
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        try
        {
            // Packs first: a design is checked against its installed pack.
            await PackSeeder.SeedAsync(db, ready.Where(f => !DesignSeeder.IsDesign(f)), logger, strict: false, stoppingToken);
            await DesignSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<DesignStore>(), scope.ServiceProvider.GetRequiredService<ReleaseCache>(),
                ready.Where(DesignSeeder.IsDesign), logger, stoppingToken);
            foreach (var path in ready) processed[path] = current[path];
        }
        catch (DbUpdateException)
        {
            // Another replica or a Studio publish stored the same release first. The next scan retries and finds it stored.
            logger.LogInformation("A pack release was published concurrently; the watcher retries on its next scan.");
        }
    }

    private Dictionary<string, PackFileStamp> Scan()
    {
        var files = new List<string>();
        foreach (var directory in PackSeeder.Directories(configuration, environment))
        {
            if (!Directory.Exists(directory))
            {
                if (missing.Add(directory)) logger.LogWarning("Watched pack directory {Directory} does not exist.", directory);
                continue;
            }
            missing.Remove(directory);
            files.AddRange(PackSeeder.AllFiles([directory]));
        }
        return PackFileStamp.ReadAll(files);
    }
}
