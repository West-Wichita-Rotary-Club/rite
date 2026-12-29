using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Rite.Api.Cms;
using Rite.Api.Data;

namespace Rite.Api.Seo;

// The site's wording and content in English, including everything changed on the site.
public sealed class SeoContent
{
    private static readonly JsonNode BuiltIn = LoadBuiltIn();

    private readonly Dictionary<string, JsonArray> _items = [];
    private readonly Dictionary<string, string> _changedText = [];

    public static async Task<SeoContent> LoadAsync(RiteDbContext db, IEnumerable<string> surfaces, CancellationToken cancellationToken)
    {
        string[] wanted = [.. surfaces, "site-text"];
        var content = new SeoContent();
        foreach (var document in await db.ContentDocuments.AsNoTracking()
                     .Where(d => wanted.Contains(d.Surface)).ToListAsync(cancellationToken))
        {
            var list = ContentSchema.Find(document.Surface)!.List;
            content._items[document.Surface] = JsonNode.Parse(document.Json)?[list]?.AsArray() ?? [];
        }
        foreach (var item in content.Items("site-text"))
        {
            content._changedText[English(item["id"])] = English(item["text"]);
        }
        return content;
    }

    public IEnumerable<JsonNode> Items(string surface) =>
        _items.GetValueOrDefault(surface, []).OfType<JsonNode>();

    // The same lookup as t() in src/Rite.Web/src/i18n.jsx
    public string Text(string id)
    {
        if (_changedText.TryGetValue(id, out var changed) && changed.Length > 0)
        {
            return changed;
        }
        var node = id.Split('.').Aggregate(BuiltIn["en"], (value, key) => (value as JsonObject)?[key]);
        return node is JsonValue ? English(node) : throw new KeyNotFoundException($"copy.json has no '{id}'.");
    }

    // A plain text, or the English of { en, es }
    public static string English(JsonNode? node) => node switch
    {
        JsonObject localized => English(localized["en"]),
        JsonValue value when value.TryGetValue<string>(out var text) => text,
        _ => ""
    };

    // The same address as schoolSlug() in src/Rite.Web/src/lib/schools.js
    public static string SchoolPath(JsonNode school)
    {
        var slug = new StringBuilder();
        foreach (var c in $"{English(school["type"])}-{English(school["name"])}".ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (char.IsAsciiLetterOrDigit(c))
            {
                slug.Append(c);
            }
            else if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && slug.Length > 0 && slug[^1] != '-')
            {
                slug.Append('-');
            }
        }
        return $"/schools/{slug.ToString().TrimEnd('-')}";
    }

    private static JsonNode LoadBuiltIn()
    {
        using var stream = typeof(SeoContent).Assembly.GetManifestResourceStream("copy.json")!;
        return JsonNode.Parse(stream)!;
    }
}
