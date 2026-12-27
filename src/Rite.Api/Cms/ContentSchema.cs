using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Rite.Api.Cms;

public record ContentField(
    string Name, string Type, bool Required = false, string[]? Options = null, ContentField[]? Fields = null);

public record ContentSurface(string Name, string List, ContentField[] Fields);

// What can be edited on the site, and how. The editing page builds its forms from
// this list, and Merge accepts nothing outside it, so internal fields an item also
// carries (source notes, verification status) pass through an edit unchanged.
// Each surface's first field is what its items are called in lists.
public static partial class ContentSchema
{
    private const int MaxText = 300;
    private const int MaxLongText = 6000;

    private static readonly string[] Bands = ["azure", "royal", "gold", "turquoise", "cranberry"];
    private static readonly string[] Countries = ["usa", "panama", "argentina"];
    private static readonly string[] Roles = ["teacher", "host", "leader", "coordinator", "school"];

    private static readonly ContentField Audiences = new("audiences", "choices", Options: ["recruiting", "alumni", "active"]);

    public static readonly ContentSurface[] Surfaces =
    [
        new("site-text", "items", [new("text", "localized-long", true)]),
        new("stories", "stories",
        [
            new("title", "localized", true), new("excerpt", "localized-long", true), new("tag", "localized", true),
            new("year", "text", true), new("author", "text", true), new("role", "localized", true),
            new("country", "select", true, Countries), new("band", "select", true, Bands), Audiences
        ]),
        new("timeline", "milestones",
            [new("title", "localized", true), new("year", "text", true), new("body", "localized-long", true)]),
        new("alumni", "profiles",
        [
            new("name", "text", true), new("place", "localized", true), new("summary", "localized-long", true),
            new("country", "select", true, Countries), new("participation", "participation", true, Roles), Audiences,
            new("memories", "list", Fields: [new("title", "localized", true), new("body", "localized-long", true)]),
            new("pictures", "list", Fields: [new("caption", "localized-long", true)]),
            new("suggestions", "list", Fields: [new("text", "localized-long", true)])
        ]),
        new("schools", "schools",
        [
            new("name", "text", true), new("desc", "localized-long", true), new("place", "text", true),
            new("since", "text", true), new("hosted", "text", true),
            new("type", "select", true, ["school", "club"]), new("band", "select", true, Bands)
        ]),
        new("resources", "resources",
            [new("title", "localized", true), new("body", "localized-long", true), Audiences]),
        new("faq", "faqs",
        [
            new("question", "localized", true), new("answer", "localized-long", true),
            new("category", "select", true, ["general", "host"])
        ]),
        new("guide", "topics",
        [
            new("title", "localized", true), new("steps", "localized-long", true), new("tip", "localized-long"),
            new("audience", "select", true, ["everyone", "teacher", "host", "leader", "editor", "coordinator"])
        ]),
        new("impact", "metrics",
            [new("label", "localized", true), new("value", "text", true), new("asOf", "localized")]),
        new("program-cycle", "phases",
        [
            new("title", "localized", true), new("period", "localized", true), new("body", "localized-long", true),
            new("direction", "select", true, ["inbound", "outbound", "shared"])
        ])
    ];

    public static ContentSurface? Find(string? name) => Surfaces.FirstOrDefault(s => s.Name == name);

    public static bool IsSiteTextId(string? id) => id is { Length: <= 100 } && SiteTextId().IsMatch(id);

    // Returns the item with the submitted fields applied, or the name of the first
    // field that isn't acceptable.
    public static (JsonObject? Item, string? InvalidField) Merge(ContentField[] fields, JsonObject? existing, JsonObject submitted)
    {
        var item = (JsonObject?)existing?.DeepClone() ?? [];
        var unknown = submitted.FirstOrDefault(p => fields.All(f => f.Name != p.Key));
        if (unknown.Key is not null)
        {
            return (null, unknown.Key);
        }

        foreach (var field in fields)
        {
            if (!submitted.TryGetPropertyValue(field.Name, out var value))
            {
                if (field.Required && existing is null)
                {
                    return (null, field.Name);
                }
                if (existing is null && field.Type is "choices" or "list" && !item.ContainsKey(field.Name))
                {
                    item[field.Name] = new JsonArray();
                }
                continue;
            }

            var clean = Clean(field, item[field.Name], value);
            if (clean is null)
            {
                if (field.Required || !IsBlank(value))
                {
                    return (null, field.Name);
                }
                item.Remove(field.Name);
                continue;
            }
            item[field.Name] = clean;
        }
        return (item, null);
    }

    private static JsonNode? Clean(ContentField field, JsonNode? existing, JsonNode? value) => field.Type switch
    {
        "text" => Text(value, MaxText),
        "localized" => Localized(existing, value, MaxText),
        "localized-long" => Localized(existing, value, MaxLongText),
        "select" => Text(value, MaxText) is { } choice && field.Options!.Contains(choice.GetValue<string>()) ? choice : null,
        "choices" => Choices(field, value),
        "participation" => Participation(field, value),
        "list" => List(field, existing, value),
        _ => null
    };

    private static bool IsBlank(JsonNode? value) => value switch
    {
        null => true,
        JsonValue text => text.TryGetValue<string>(out var s) && string.IsNullOrWhiteSpace(s),
        JsonObject localized => localized.All(p => p.Value is null or JsonValue && IsBlank(p.Value)),
        _ => false
    };

    private static JsonValue? Text(JsonNode? value, int max) =>
        value is JsonValue v && v.TryGetValue<string>(out var text) && text.Trim() is { Length: > 0 } trimmed && trimmed.Length <= max
            ? JsonValue.Create(trimmed)
            : null;

    // Spanish may be left out: the site then shows the English until someone translates it
    private static JsonObject? Localized(JsonNode? existing, JsonNode? value, int max)
    {
        if (value is not JsonObject submitted || submitted.Any(p => p.Key is not ("en" or "es")) ||
            Text(submitted["en"], max) is not { } english)
        {
            return null;
        }
        var spanish = Text(submitted["es"], max);
        if (spanish is null && !IsBlank(submitted["es"]))
        {
            return null;
        }
        var result = existing is JsonObject old ? (JsonObject)old.DeepClone() : [];
        result["en"] = english;
        result.Remove("es");
        if (spanish is not null)
        {
            result["es"] = spanish;
        }
        return result;
    }

    private static JsonArray? Choices(ContentField field, JsonNode? value)
    {
        if (value is not JsonArray submitted)
        {
            return null;
        }
        var chosen = submitted.Select(v => Text(v, MaxText)?.GetValue<string>()).ToList();
        return chosen.All(c => field.Options!.Contains(c))
            ? new JsonArray(chosen.Distinct().Select(c => (JsonNode?)JsonValue.Create(c)).ToArray())
            : null;
    }

    // [{ role, years: [2019, 2023] }] or [{ role, range: { start, end } }]
    private static JsonArray? Participation(ContentField field, JsonNode? value)
    {
        if (value is not JsonArray { Count: > 0 and <= 20 } submitted)
        {
            return null;
        }
        var result = new JsonArray();
        foreach (var entry in submitted)
        {
            if (entry is not JsonObject row || Text(row["role"], MaxText) is not { } role ||
                !field.Options!.Contains(role.GetValue<string>()))
            {
                return null;
            }
            var clean = new JsonObject { ["role"] = role };
            if (row["range"] is JsonObject range && Year(range["start"]) is { } start && Year(range["end"]) is { } end && start <= end)
            {
                clean["range"] = new JsonObject { ["start"] = start, ["end"] = end };
            }
            else if (row["years"] is JsonArray { Count: > 0 and <= 60 } years && years.All(y => Year(y) is not null))
            {
                clean["years"] = new JsonArray(years.Select(y => (JsonNode?)JsonValue.Create(Year(y)!.Value)).ToArray());
            }
            else
            {
                return null;
            }
            result.Add(clean);
        }
        return result;
    }

    private static int? Year(JsonNode? value) =>
        value is JsonValue v && v.TryGetValue<int>(out var year) && year is >= 1900 and <= 2100 ? year : null;

    // The wording of entries an item already has. Entries can't be added or removed
    // here: a picture needs a file, and members' own memories have their own review.
    private static JsonArray? List(ContentField field, JsonNode? existing, JsonNode? value)
    {
        var old = existing as JsonArray ?? [];
        if (value is not JsonArray submitted || submitted.Count != old.Count)
        {
            return null;
        }
        var result = new JsonArray();
        for (var i = 0; i < old.Count; i++)
        {
            if (old[i] is not JsonObject before || submitted[i] is not JsonObject after ||
                Merge(field.Fields!, before, after).Item is not { } merged)
            {
                return null;
            }
            result.Add(merged);
        }
        return result;
    }

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9-]*(\.[A-Za-z0-9-]+)*$")]
    private static partial Regex SiteTextId();
}
