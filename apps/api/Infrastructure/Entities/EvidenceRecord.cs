using LearnForge.Core;

namespace LearnForge.Api;

// Append-only: one row per question per attempt, written when its feedback is released. A cross-check adds a row for each
// part after its first run.
public sealed class EvidenceRecord
{
    public long Id { get; set; }
    public string UserId { get; set; } = "";
    public string PackId { get; set; } = "";
    public string ReleaseId { get; set; } = "";
    public string AttemptId { get; set; } = "";
    public string QuestionId { get; set; } = "";
    public string FamilyId { get; set; } = "";
    public string[] ObjectiveIds { get; set; } = [];
    public EvidenceSource Source { get; set; }
    public bool Answered { get; set; }
    public bool FullyCorrect { get; set; }
    public decimal Earned { get; set; }
    public decimal Possible { get; set; }
    // The slot of a cross-check part. Empty, never null, for a whole question: unique indexes treat nulls as different.
    public string PartId { get; set; } = "";
    // How many runs a cross-check took. Set only on its whole-check row.
    public int? Runs { get; set; }
    // How sure the learner was, when they said so. It never changes a score or mastery.
    public Confidence? Confidence { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}
