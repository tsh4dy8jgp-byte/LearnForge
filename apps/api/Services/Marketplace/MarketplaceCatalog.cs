using System.Text.RegularExpressions;

namespace LearnForge.Api.Services.Marketplace;

// Reads listings from Marketplace:Directory (default: the bundled marketplace folder). Every pack file is compiled with
// ContentEngine, so a listing shows the same counts and version an install would publish. Loading is lenient: an invalid
// entry is logged and skipped. The result is reused until the index or a listed file changes on disk.
public sealed partial class MarketplaceCatalog(IConfiguration configuration, IHostEnvironment environment, ILogger<MarketplaceCatalog> logger)
{
    private readonly Lock gate = new();
    private (string Fingerprint, MarketplaceListing[] Listings) cached = ("", []);

    public string Directory => configuration["Marketplace:Directory"] is { Length: > 0 } configured
        ? Path.GetFullPath(configured, environment.ContentRootPath)
        : Path.Combine(AppContext.BaseDirectory, "marketplace");

    public MarketplaceListing? Find(string packId) => Listings().FirstOrDefault(l => l.Pack.Id == packId);

    public MarketplaceListing[] Listings()
    {
        var root = Directory;
        var index = Path.Combine(root, "index.json");
        if (!File.Exists(index)) return [];
        lock (gate)
        {
            var entries = Read(index);
            var fingerprint = Fingerprint(index, root, entries);
            if (fingerprint == cached.Fingerprint) return cached.Listings;
            cached = (fingerprint, Load(root, entries));
            return cached.Listings;
        }
    }

    private MarketplaceEntry[] Read(string index)
    {
        try
        {
            // Entries are read one at a time, so a field this version does not know costs one listing and not all of them.
            var entries = new List<MarketplaceEntry>();
            foreach (var element in Json.Read<MarketplaceIndex>(File.ReadAllText(index)).Listings)
                try { entries.Add(Json.Read<MarketplaceEntry>(element.GetRawText())); }
                catch (System.Text.Json.JsonException e) { logger.LogWarning("Skipped an unreadable marketplace listing: {Message}", e.Message); }
            return entries.ToArray();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            logger.LogWarning("Could not read marketplace index {Path}: {Message}", index, e.Message);
            return [];
        }
    }

    private static string Fingerprint(string index, string root, MarketplaceEntry[] entries) =>
        string.Join('|', entries.SelectMany(e => new[] { e.File, e.Design ?? "" }).Select(f => Resolve(root, f) is { } path && File.Exists(path) ? File.GetLastWriteTimeUtc(path).Ticks : 0)
            .Prepend(File.GetLastWriteTimeUtc(index).Ticks));

    // Listing files must stay inside the marketplace folder.
    private static string? Resolve(string root, string file)
    {
        if (string.IsNullOrWhiteSpace(file) || Path.IsPathRooted(file)) return null;
        var full = Path.GetFullPath(file, root);
        return full.StartsWith(Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? full : null;
    }

    private MarketplaceListing[] Load(string root, MarketplaceEntry[] entries)
    {
        var listings = new List<MarketplaceListing>();
        foreach (var entry in entries)
        {
            var problem = Check(entry);
            var path = Resolve(root, entry.File);
            if (problem is null && path is null) problem = "the file must be a relative path inside the marketplace folder";
            if (problem is null && !File.Exists(path)) problem = "the file does not exist";
            if (problem is null && new FileInfo(path!).Length > ContentEngine.MaxSourceBytes + 3) problem = "the pack source exceeds 2 MB";
            Compilation? compiled = null;
            if (problem is null)
            {
                compiled = ContentEngine.Compile(File.ReadAllText(path!));
                if (!compiled.Success)
                    problem = string.Join("; ", compiled.Diagnostics.Take(5).Select(d => $"{d.Code} {d.Path}: {d.Message}"));
                else if (listings.Any(l => l.Pack.Id == compiled.Pack!.Id))
                    problem = $"pack {compiled.Pack!.Id} is already listed";
            }
            if (problem is not null)
            {
                logger.LogWarning("Skipped marketplace listing {File}: {Problem}", entry.File, problem);
                continue;
            }
            var design = Design(root, entry, compiled!.Pack!);
            listings.Add(new(entry, compiled.Pack!, compiled.Hash, design?.Design, design?.Hash));
        }
        return listings.ToArray();
    }

    // A bad design never hides its pack: the listing appears with the site's look.
    private DesignCompilation? Design(string root, MarketplaceEntry entry, Pack pack)
    {
        if (entry.Design is null) return null;
        var path = Resolve(root, entry.Design);
        string? problem;
        if (path is null || !File.Exists(path)) problem = "the design file is missing or outside the marketplace folder";
        else if (new FileInfo(path).Length > DesignEngine.MaxSourceBytes + 3) problem = "the design exceeds 200 KB";
        else
        {
            var compiled = DesignEngine.Compile(File.ReadAllText(path));
            var diagnostics = compiled.Success ? DesignEngine.ValidateFor(compiled.Design!, pack) : compiled.Diagnostics;
            if (diagnostics.Length == 0) return compiled;
            problem = string.Join("; ", diagnostics.Take(5).Select(d => $"{d.Code} {d.Path}: {d.Message}"));
        }
        logger.LogWarning("Ignored the design of marketplace listing {File}: {Problem}", entry.File, problem);
        return null;
    }

    private static string? Check(MarketplaceEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Publisher) || entry.Publisher.Length > 80) return "publisher must be 1 to 80 characters";
        if (string.IsNullOrWhiteSpace(entry.Category) || entry.Category.Length > 40) return "category must be 1 to 40 characters";
        if (entry.Price is { } price && (price.Amount is <= 0 or > 100_000 || !Currency().IsMatch(price.Currency)))
            return "price needs a positive amount and a three-letter currency code";
        return null;
    }

    [GeneratedRegex("^[A-Z]{3}$")]
    private static partial Regex Currency();
}
