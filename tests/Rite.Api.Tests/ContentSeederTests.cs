using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Rite.Api.Data;
using Xunit;

namespace Rite.Api.Tests;

public class ContentSeederTests : IDisposable
{
    private static readonly string[] ExpectedSurfaces =
    [
        "timeline", "stories", "alumni", "resources", "faq", "impact", "program-cycle", "schools", "site-text", "guide"
    ];

    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"rite-seeder-tests-{Guid.NewGuid():N}.db");
    private readonly string _contentDirectory = Path.Combine(AppContext.BaseDirectory, "content");

    private RiteDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<RiteDbContext>()
            .UseSqlite($"Data Source={_dbPath}")
            .Options;
        return new RiteDbContext(options);
    }

    [Fact]
    public async Task SeedAsync_seeds_every_expected_surface()
    {
        using var db = CreateContext();
        await ContentSeeder.SeedAsync(db, _contentDirectory);

        var surfaces = await db.ContentDocuments.Select(d => d.Surface).ToListAsync();
        Assert.Equal(ExpectedSurfaces.OrderBy(s => s), surfaces.OrderBy(s => s));
    }

    [Theory]
    [InlineData("timeline")]
    [InlineData("stories")]
    [InlineData("alumni")]
    [InlineData("resources")]
    [InlineData("faq")]
    [InlineData("impact")]
    [InlineData("program-cycle")]
    [InlineData("guide")]
    public async Task SeedAsync_stores_the_source_file_verbatim(string surface)
    {
        using var db = CreateContext();
        await ContentSeeder.SeedAsync(db, _contentDirectory);

        var expected = await File.ReadAllTextAsync(Path.Combine(_contentDirectory, $"{surface}.json"));
        var stored = await db.ContentDocuments.FindAsync(surface);

        Assert.NotNull(stored);
        Assert.Equal(expected, stored!.Json);
    }

    [Fact]
    public async Task SeedAsync_seeds_schools_as_valid_json_with_four_entries()
    {
        using var db = CreateContext();
        await ContentSeeder.SeedAsync(db, _contentDirectory);

        var stored = await db.ContentDocuments.FindAsync("schools");
        Assert.NotNull(stored);

        using var parsed = JsonDocument.Parse(stored!.Json);
        var schools = parsed.RootElement.GetProperty("schools");
        Assert.Equal(4, schools.GetArrayLength());
        Assert.Equal("Rotary Club of West Wichita", schools[3].GetProperty("name").GetString());
    }

    [Fact]
    public async Task SeedAsync_keeps_content_that_was_edited_on_the_site()
    {
        using (var db = CreateContext())
        {
            await ContentSeeder.SeedAsync(db, _contentDirectory);
            (await db.ContentDocuments.FindAsync("faq"))!.Json = """{"faqs":[]}""";
            await db.SaveChangesAsync();
        }

        using var restarted = CreateContext();
        await ContentSeeder.SeedAsync(restarted, _contentDirectory);

        Assert.Equal(ExpectedSurfaces.Length, await restarted.ContentDocuments.CountAsync());
        Assert.Equal("""{"faqs":[]}""", (await restarted.ContentDocuments.FindAsync("faq"))!.Json);
    }

    // The tables as version r2 created them on the live server
    [Fact]
    public async Task SeedAsync_upgrades_a_live_database_and_keeps_its_accounts()
    {
        using var db = CreateContext();
        await db.Database.EnsureCreatedAsync();
        await db.Database.ExecuteSqlRawAsync("""
            DROP TABLE "SiteContent"; DROP TABLE "ContentChanges"; DROP TABLE "TranslationChecks";
            ALTER TABLE "Accounts" DROP COLUMN "IsEditor"; ALTER TABLE "Accounts" DROP COLUMN "BoardAccess";
            DROP TABLE "BoardPosts"; DROP TABLE "BoardTopics"; DROP TABLE "BoardReads"; DROP TABLE "BoardReports"; DROP TABLE "Feedback";
            CREATE TABLE "ContentDocuments" ("Surface" TEXT NOT NULL PRIMARY KEY, "Json" TEXT NOT NULL, "SeededAt" TEXT NOT NULL);
            INSERT INTO "ContentDocuments" VALUES ('faq', 'old', '2026-12-26');
            INSERT INTO "Accounts" ("Id","Email","PasswordHash","Name","Role","Country","City","Languages","Years","Bio","CreatedAt","IsCoordinator","IsActive")
            VALUES ('11111111-1111-1111-1111-111111111111','lead@example.com','x','Lead','','','','','','','2026-12-26 00:00:00+00:00',1,1);
            """);

        await ContentSeeder.SeedAsync(db, _contentDirectory);
        await ContentSeeder.SeedAsync(db, _contentDirectory);

        var account = await db.Accounts.SingleAsync();
        Assert.True(account.IsCoordinator);
        Assert.False(account.IsEditor);
        Assert.Equal(BoardAccess.None, account.BoardAccess);
        Assert.Empty(await db.BoardPosts.ToListAsync());
        Assert.Empty(await db.BoardReports.ToListAsync());
        Assert.Empty(await db.Feedback.ToListAsync());
        Assert.Equal(ExpectedSurfaces.Length, await db.ContentDocuments.CountAsync());
        Assert.Empty(await db.ContentChanges.ToListAsync());
    }

    public void Dispose()
    {
        // Only this database's: ClearAllPools would break tests running at the same time
        using (var connection = new SqliteConnection($"Data Source={_dbPath}"))
        {
            SqliteConnection.ClearPool(connection);
        }
        if (File.Exists(_dbPath))
        {
            File.Delete(_dbPath);
        }
    }
}
