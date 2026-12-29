using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Rite.Api.Accounts;
using Rite.Api.Cms;

namespace Rite.Api.Data;

// Fills in a content surface the first time the site runs with it. After that people
// edit it on the site. A new version of docs/content/*.json still reaches the items that
// nobody has edited there; an item with a published or waiting change is left alone.
public static class ContentSeeder
{
    private static readonly JsonSerializerOptions StoredJson = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly string[] FileBackedSurfaces =
    [
        "timeline", "stories", "alumni", "resources", "faq", "impact", "program-cycle", "guide"
    ];

    public static async Task SeedAsync(RiteDbContext db, string contentDirectory, CancellationToken cancellationToken = default)
    {
        await DatabaseUpgrade.RunAsync(db, cancellationToken);

        var edited = (await db.ContentChanges.AsNoTracking()
                .Where(c => c.Status != ReviewStatus.Rejected)
                .Select(c => new { c.Surface, c.ItemId }).ToListAsync(cancellationToken))
            .Select(c => (c.Surface, c.ItemId)).ToHashSet();

        foreach (var surface in FileBackedSurfaces)
        {
            var path = Path.Combine(contentDirectory, $"{surface}.json");
            await AddOrRefreshAsync(db, surface, File.ReadAllText(path), edited);
        }

        await AddOrRefreshAsync(db, "schools", SchoolsSeed.ToJson(), edited);
        // Only wording changed on the site; src/Rite.Web/src/copy.json has the rest
        await AddOrRefreshAsync(db, "site-text", """{"items":[]}""", edited);

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task AddOrRefreshAsync(
        RiteDbContext db, string surface, string shipped, HashSet<(string Surface, string ItemId)> edited)
    {
        var document = await db.ContentDocuments.FindAsync(surface);
        if (document is null)
        {
            db.ContentDocuments.Add(new ContentDocument { Surface = surface, Json = shipped, UpdatedAt = DateTimeOffset.UtcNow });
            return;
        }

        var list = ContentSchema.Find(surface)!.List;
        var current = JsonNode.Parse(document.Json)!;
        var next = JsonNode.Parse(shipped)!;
        var shippedItems = next[list]!.AsArray().ToDictionary(Id, item => item!);
        var items = new JsonArray();
        foreach (var item in current[list]!.AsArray())
        {
            var useShipped = shippedItems.Remove(Id(item), out var newer) && !edited.Contains((surface, Id(item)));
            items.Add((useShipped ? newer : item)!.DeepClone());
        }
        // Not on the site: new in this version, unless someone deleted it there
        foreach (var (_, item) in shippedItems.Where(s => !edited.Contains((surface, s.Key))))
        {
            items.Add(item.DeepClone());
        }
        next[list] = items;

        if (!JsonNode.DeepEquals(current, next))
        {
            document.Json = next.ToJsonString(StoredJson);
            document.UpdatedAt = DateTimeOffset.UtcNow;
        }
    }

    private static string Id(JsonNode? item) => item!["id"]!.GetValue<string>();
}
