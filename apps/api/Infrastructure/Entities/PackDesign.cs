namespace LearnForge.Api;

// Immutable, like PackRelease. The highest revision for a pack is live.
public sealed class PackDesign
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string PackId { get; set; } = "";
    public int Revision { get; set; }
    public string DesignJson { get; set; } = "";
    public string Hash { get; set; } = "";
    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;
}
