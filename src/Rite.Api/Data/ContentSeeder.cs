namespace Rite.Api.Data;

// Fills in a content surface the first time the site runs with it. After that the
// database owns the content and people edit it on the site, so later changes to
// docs/content/*.json do not reach a database that already has the surface.
public static class ContentSeeder
{
    private static readonly string[] FileBackedSurfaces =
    [
        "timeline", "stories", "alumni", "resources", "faq", "impact", "program-cycle", "guide"
    ];

    public static async Task SeedAsync(RiteDbContext db, string contentDirectory, CancellationToken cancellationToken = default)
    {
        await DatabaseUpgrade.RunAsync(db, cancellationToken);

        foreach (var surface in FileBackedSurfaces)
        {
            var path = Path.Combine(contentDirectory, $"{surface}.json");
            await AddIfMissingAsync(db, surface, () => File.ReadAllText(path));
        }

        await AddIfMissingAsync(db, "schools", SchoolsSeed.ToJson);
        // Only wording changed on the site; src/Rite.Web/src/i18n.jsx has the rest
        await AddIfMissingAsync(db, "site-text", () => """{"items":[]}""");

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task AddIfMissingAsync(RiteDbContext db, string surface, Func<string> read)
    {
        if (await db.ContentDocuments.FindAsync(surface) is null)
        {
            db.ContentDocuments.Add(new ContentDocument { Surface = surface, Json = read(), UpdatedAt = DateTimeOffset.UtcNow });
        }
    }
}
