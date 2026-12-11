using LearnForge.Core;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LearnForge.Api;

public class AppDb(DbContextOptions options) : IdentityDbContext<User>(options)
{
    public DbSet<PackRelease> Packs => Set<PackRelease>();
    public DbSet<Attempt> Attempts => Set<Attempt>();
    public DbSet<ResponseEvent> Responses => Set<ResponseEvent>();
    public DbSet<LessonProgress> LessonProgress => Set<LessonProgress>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<PackRating> Ratings => Set<PackRating>();
    public DbSet<EvidenceRecord> Evidence => Set<EvidenceRecord>();
    public DbSet<AuditEvent> Audit => Set<AuditEvent>();
    public DbSet<AuthoringDraft> Drafts => Set<AuthoringDraft>();
    public DbSet<FlashcardState> FlashcardStates => Set<FlashcardState>();
    public DbSet<FlashcardSession> FlashcardSessions => Set<FlashcardSession>();
    public DbSet<FlashcardEvent> FlashcardEvents => Set<FlashcardEvent>();

    public DbSet<WritingState> WritingStates => Set<WritingState>();
    public DbSet<WritingSession> WritingSessions => Set<WritingSession>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Every stored time is UTC. SQLite reads it back without a kind, which would serialize without "Z".
        builder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        builder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<WritingState>().HasKey(x => new { x.UserId, x.PackId, x.CharacterId });
        builder.Entity<WritingState>().Property(x => x.Revision).IsConcurrencyToken();
        builder.Entity<WritingState>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<WritingSession>().HasIndex(x => new { x.UserId, x.PackId, x.StartKey }).IsUnique();
        builder.Entity<WritingSession>().HasIndex(x => x.ActiveKey).IsUnique();
        builder.Entity<WritingSession>().Property(x => x.Revision).IsConcurrencyToken();
        builder.Entity<WritingSession>().Property(x => x.Mode).HasConversion<string>();
        builder.Entity<WritingSession>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<WritingSession>().HasOne<PackRelease>().WithMany().HasForeignKey(x => x.ReleaseId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FlashcardState>().HasKey(x => new { x.UserId, x.PackId, x.UnitId });
        builder.Entity<FlashcardState>().Property(x => x.Revision).IsConcurrencyToken();
        builder.Entity<FlashcardState>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<FlashcardSession>().HasIndex(x => new { x.UserId, x.PackId, x.StartKey }).IsUnique();
        builder.Entity<FlashcardSession>().HasIndex(x => x.ActiveKey).IsUnique();
        builder.Entity<FlashcardSession>().Property(x => x.Revision).IsConcurrencyToken();
        builder.Entity<FlashcardSession>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<FlashcardSession>().HasOne<PackRelease>().WithMany().HasForeignKey(x => x.ReleaseId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FlashcardEvent>().HasIndex(x => new { x.SessionId, x.RequestId }).IsUnique();
        builder.Entity<FlashcardEvent>().HasOne<FlashcardSession>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<FlashcardEvent>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<FlashcardEvent>().Property(x => x.Rating).HasConversion<string>();
        // Stored in lower case, the spelling used before the column was typed and inside replay fingerprints.
        builder.Entity<FlashcardEvent>().Property(x => x.Operation).HasConversion(
            v => v.ToString().ToLowerInvariant(), v => Enum.Parse<FlashcardOperation>(v, true));
        builder.Entity<AuthoringDraft>().Property(x => x.Title).HasMaxLength(120);
        builder.Entity<AuthoringDraft>().Property(x => x.Revision).IsConcurrencyToken();
        builder.Entity<AuthoringDraft>().HasIndex(x => new { x.OwnerId, x.UpdatedAt });
        builder.Entity<AuthoringDraft>().HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<PackRelease>().HasIndex(x => new { x.PackId, x.Version }).IsUnique();
        builder.Entity<Attempt>().HasIndex(x => new { x.UserId, x.StartKey }).IsUnique();
        builder.Entity<Attempt>().HasIndex(x => x.ActiveKey).IsUnique();
        builder.Entity<Attempt>().HasIndex(x => new { x.UserId, x.PackId, x.StartedAt });
        builder.Entity<Attempt>().Property(x => x.Mode).HasConversion<string>();
        builder.Entity<Attempt>().Property(x => x.Size).HasConversion<string>();
        builder.Entity<Attempt>().Property(x => x.Status).HasConversion<string>();
        builder.Entity<Attempt>().Property(x => x.Focus).HasConversion<string>();
        builder.Entity<Attempt>().Property(x => x.Revision).IsConcurrencyToken();
        builder.Entity<Attempt>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Attempt>().HasOne<PackRelease>().WithMany().HasForeignKey(x => x.PackReleaseId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ResponseEvent>().HasIndex(x => new { x.AttemptId, x.RequestId }).IsUnique();
        builder.Entity<ResponseEvent>().HasOne<Attempt>().WithMany().HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<LessonProgress>().HasKey(x => new { x.UserId, x.PackId, x.LessonId });
        builder.Entity<LessonProgress>().Property(x => x.ContentHash).IsConcurrencyToken();
        builder.Entity<LessonProgress>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Enrollment>().HasKey(x => new { x.UserId, x.PackId });
        builder.Entity<Enrollment>().Property(x => x.Status).HasConversion<string>();
        builder.Entity<Enrollment>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<PackRating>().HasKey(x => new { x.UserId, x.PackId });
        builder.Entity<PackRating>().HasIndex(x => x.PackId);
        builder.Entity<PackRating>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        // The unique index makes ledger writes idempotent per attempt and question.
        builder.Entity<EvidenceRecord>().HasIndex(x => new { x.AttemptId, x.QuestionId }).IsUnique();
        builder.Entity<EvidenceRecord>().HasIndex(x => new { x.UserId, x.PackId, x.At });
        builder.Entity<EvidenceRecord>().Property(x => x.Source).HasConversion<string>();
        builder.Entity<EvidenceRecord>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<EvidenceRecord>().HasOne<Attempt>().WithMany().HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Cascade);
    }
}
