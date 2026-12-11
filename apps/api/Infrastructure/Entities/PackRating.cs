namespace LearnForge.Api;

// One star rating per learner and pack. Keyed by pack ID, so a rating carries across releases.
public sealed class PackRating
{
    public string UserId { get; set; } = "";
    public string PackId { get; set; } = "";
    public int Stars { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
