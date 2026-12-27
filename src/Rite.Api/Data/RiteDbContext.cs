using Microsoft.EntityFrameworkCore;

namespace Rite.Api.Data;

public class RiteDbContext(DbContextOptions<RiteDbContext> options) : DbContext(options)
{
    public DbSet<ContentDocument> ContentDocuments => Set<ContentDocument>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AlumniClaim> AlumniClaims => Set<AlumniClaim>();
    public DbSet<Memory> Memories => Set<Memory>();
    public DbSet<ContentChange> ContentChanges => Set<ContentChange>();
    public DbSet<TranslationCheck> TranslationChecks => Set<TranslationCheck>();
    public DbSet<BoardTopic> BoardTopics => Set<BoardTopic>();
    public DbSet<BoardPost> BoardPosts => Set<BoardPost>();
    public DbSet<BoardRead> BoardReads => Set<BoardRead>();
    public DbSet<BoardReport> BoardReports => Set<BoardReport>();
    public DbSet<FeedbackItem> Feedback => Set<FeedbackItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ContentDocument>(entity =>
        {
            // Not the older "ContentDocuments" table, which earlier versions overwrite
            // from their files at every start: rolling back must not lose edits.
            entity.ToTable("SiteContent");
            entity.HasKey(d => d.Surface);
            entity.Property(d => d.UpdatedAt).IsConcurrencyToken();
            entity.Property(d => d.Surface).HasMaxLength(64);
        });

        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Email).HasMaxLength(256);
            entity.HasIndex(a => a.Email).IsUnique();
            entity.Property(a => a.IsEditor).HasDefaultValue(false);
            entity.Property(a => a.BoardAccess).HasDefaultValue(BoardAccess.None);
        });

        modelBuilder.Entity<ContentChange>().HasIndex(c => c.Status);
        modelBuilder.Entity<TranslationCheck>().HasKey(c => new { c.Surface, c.ItemId });

        modelBuilder.Entity<BoardPost>(entity =>
        {
            entity.HasOne<BoardTopic>().WithMany().HasForeignKey(p => p.TopicId);
            entity.HasIndex(p => new { p.TopicId, p.Id });
        });
        modelBuilder.Entity<BoardRead>().HasKey(r => new { r.AccountId, r.TopicId });
        modelBuilder.Entity<BoardReport>().HasIndex(r => r.PostId);

        modelBuilder.Entity<AlumniClaim>(entity =>
        {
            entity.HasKey(c => c.Id);
            // One claim per account: PUT /api/account/claim always updates this
            // row in place rather than ever accumulating a second one.
            entity.HasIndex(c => c.AccountId).IsUnique();
        });

        modelBuilder.Entity<Memory>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.HasIndex(m => m.AccountId);
        });
    }
}
