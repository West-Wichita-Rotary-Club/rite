using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using Rite.Api.Data;

namespace Rite.Api.Seo;

// Sends the React app's index.html with the title, description, link preview and text of the
// page asked for. Without this every address looks the same, and empty, to anything that
// doesn't run JavaScript. Also robots.txt and sitemap.xml.
public static partial class SeoEndpoints
{
    // Always the public address, whichever one the visitor used
    public const string Site = "https://rite-ict.org";

    private const string Image = $"{Site}/assets/RITE-Hero-Graphic.jpg";
    private const string EmptyRoot = "<div id=\"root\"></div>";
    private static readonly string[] Reading = [HttpMethods.Get, HttpMethods.Head];

    // The API must stay reachable for search engines, because pages load their content from
    // it, but its addresses are not search results.
    public static void UseSeoHeaders(this IApplicationBuilder app) => app.Use((context, next) =>
    {
        var path = context.Request.Path;
        if (path.StartsWithSegments("/api") || path.StartsWithSegments("/openapi"))
        {
            context.Response.Headers["X-Robots-Tag"] = "noindex";
        }
        return next(context);
    });

    // Must be mapped last: it answers every address that nothing else does
    public static void MapSeoPages(this IEndpointRouteBuilder app)
    {
        app.MapMethods("/robots.txt", Reading, () => Results.Text(
                $"User-agent: *\nAllow: /\n\nSitemap: {Site}/sitemap.xml\n", "text/plain", Encoding.UTF8))
            .ExcludeFromDescription();
        app.MapMethods("/sitemap.xml", Reading, SitemapAsync).ExcludeFromDescription();
        app.MapMethods("/index.html", Reading, () => Results.Redirect("/", permanent: true)).ExcludeFromDescription();
        app.MapFallback(PageAsync).WithMetadata(new HttpMethodMetadata(Reading));
    }

    private static async Task<IResult> PageAsync(
        HttpContext context, RiteDbContext db, IWebHostEnvironment environment, ILoggerFactory loggers, CancellationToken cancellationToken)
    {
        var file = environment.WebRootFileProvider.GetFileInfo("index.html");
        if (!file.Exists)
        {
            return Results.NotFound();
        }
        using var reader = new StreamReader(file.CreateReadStream());
        var template = await reader.ReadToEndAsync(cancellationToken);

        // New versions change the names of the script files, so always ask for the latest page
        context.Response.Headers.CacheControl = "no-cache";
        try
        {
            var path = context.Request.Path.Value!.TrimEnd('/').ToLowerInvariant();
            var (status, indexed, html) = await RenderAsync(template, path.Length == 0 ? "/" : path, db, cancellationToken);
            if (!indexed)
            {
                context.Response.Headers["X-Robots-Tag"] = "noindex";
            }
            return Results.Content(html, "text/html", Encoding.UTF8, status);
        }
        catch (Exception problem) when (problem is not OperationCanceledException)
        {
            // The app itself doesn't need any of this, so visitors still get the site
            loggers.CreateLogger(typeof(SeoEndpoints)).LogError(problem, "Could not add the text of {Path} to the page", context.Request.Path);
            return Results.Content(template, "text/html", Encoding.UTF8);
        }
    }

    private static async Task<(int Status, bool Indexed, string Html)> RenderAsync(
        string template, string path, RiteDbContext db, CancellationToken cancellationToken)
    {
        if (SeoPages.Find(path) is { } page)
        {
            var content = await SeoContent.LoadAsync(db, page.Surfaces, cancellationToken);
            if (!page.Indexed)
            {
                return (StatusCodes.Status200OK, false, Hidden(template, $"{content.Text(page.Title)} | RITE"));
            }
            var description = content.Text($"seo.{page.Key}.description");
            var title = content.Text(page.Title);
            var name = content.Text(page.Key switch { "alumni" => "nav.directory", "guide" => "guide.link", _ => $"nav.{page.Key}" });
            var data = page.Key switch
            {
                "home" => HomeData(content, description),
                "faq" => [Breadcrumbs((path, name)), FaqData(content)],
                _ => new[] { Breadcrumbs((path, name)) }
            };
            return (StatusCodes.Status200OK, true, Visible(template, path, title, description, new SeoBody(content).Page(page), data));
        }

        if (path.StartsWith("/schools/", StringComparison.Ordinal))
        {
            var content = await SeoContent.LoadAsync(db, ["schools"], cancellationToken);
            if (content.Items("schools").FirstOrDefault(s => SeoContent.SchoolPath(s) == path) is { } school)
            {
                var name = SeoContent.English(school["name"]);
                var description = $"{name}, {SeoContent.English(school["place"])}. {SeoContent.English(school["desc"])}";
                return (StatusCodes.Status200OK, true, Visible(template, path, $"{name} | RITE", description, new SeoBody(content).School(school),
                    Breadcrumbs(("/schools", content.Text("nav.schools")), (path, name))));
            }
        }

        // One person's page: open to anyone with the link, but not offered to search engines
        if (path.StartsWith("/alumni/", StringComparison.Ordinal))
        {
            var content = await SeoContent.LoadAsync(db, ["alumni"], cancellationToken);
            if (content.Items("alumni").Any(p => $"/alumni/{SeoContent.English(p["id"])}".ToLowerInvariant() == path))
            {
                return (StatusCodes.Status200OK, false, Hidden(template, content.Text("seo.alumni.title")));
            }
        }

        // Whether a message exists is for members only
        if (path.StartsWith("/board/", StringComparison.Ordinal) && path.LastIndexOf('/') == "/board".Length)
        {
            var content = await SeoContent.LoadAsync(db, [], cancellationToken);
            return (StatusCodes.Status200OK, false, Hidden(template, $"{content.Text("board.title")} | RITE"));
        }

        return (StatusCodes.Status404NotFound, false, Hidden(template, "Not found | RITE"));
    }

    private static string Hidden(string template, string title) =>
        Fill(template, title, "<meta name=\"robots\" content=\"noindex\">", "");

    private static string Visible(
        string template, string path, string title, string description, string body, params JsonObject[] data)
    {
        description = Shorten(description);
        var head = new StringBuilder();
        void Meta(string kind, string name, string value) =>
            head.Append($"<meta {kind}=\"{name}\" content=\"{SeoBody.Encode(value)}\">\n");

        Meta("name", "description", description);
        // Allows the large picture in search results
        Meta("name", "robots", "max-image-preview:large");
        head.Append($"<link rel=\"canonical\" href=\"{SeoBody.Encode(Site + path)}\">\n");
        Meta("property", "og:type", "website");
        Meta("property", "og:site_name", "RITE");
        Meta("property", "og:locale", "en_US");
        Meta("property", "og:url", Site + path);
        Meta("property", "og:title", title);
        Meta("property", "og:description", description);
        Meta("property", "og:image", Image);
        Meta("property", "og:image:width", "1200");
        Meta("property", "og:image:height", "675");
        Meta("property", "og:image:alt", "RITE: Teachers Crossing Borders. Wichita, Panama and Argentina.");
        Meta("name", "twitter:card", "summary_large_image");
        foreach (var item in data)
        {
            // The default JSON encoder also escapes <, > and &, so text can't end the script
            head.Append("<script type=\"application/ld+json\">").Append(item.ToJsonString(JsonSerializerOptions.Default)).Append("</script>\n");
        }
        return Fill(template, title, head.ToString(), body);
    }

    private static string Fill(string template, string title, string head, string body)
    {
        var html = TitleElement().Replace(template, _ => $"<title>{SeoBody.Encode(title)}</title>\n{head}", 1);
        return html.Replace(EmptyRoot, $"<div id=\"root\">{body}</div>", StringComparison.Ordinal);
    }

    private static string Shorten(string text)
    {
        const int Max = 160;
        return text.Length <= Max ? text : $"{text[..text.LastIndexOf(' ', Max - 1)].TrimEnd(',', '.', ';')}…";
    }

    private static JsonObject[] HomeData(SeoContent content, string description) =>
    [
        new()
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Organization",
            ["@id"] = $"{Site}/#organization",
            ["name"] = "RITE",
            ["alternateName"] = new JsonArray(content.Text("footerTitle"), "Rotary Inter-Country Teacher Exchange"),
            ["url"] = $"{Site}/",
            ["logo"] = $"{Site}/apple-touch-icon.png",
            ["image"] = Image,
            ["description"] = description,
            ["foundingDate"] = "1996",
            ["areaServed"] = new JsonArray("Wichita, Kansas", "Panama", "Argentina")
        },
        new()
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "WebSite",
            ["name"] = "RITE",
            ["alternateName"] = content.Text("footerTitle"),
            ["url"] = $"{Site}/",
            ["publisher"] = new JsonObject { ["@id"] = $"{Site}/#organization" }
        }
    ];

    private static JsonObject FaqData(SeoContent content) => new()
    {
        ["@context"] = "https://schema.org",
        ["@type"] = "FAQPage",
        ["mainEntity"] = new JsonArray([.. content.Items("faq").Select(faq => new JsonObject
        {
            ["@type"] = "Question",
            ["name"] = SeoContent.English(faq["question"]),
            ["acceptedAnswer"] = new JsonObject { ["@type"] = "Answer", ["text"] = SeoContent.English(faq["answer"]) }
        })])
    };

    private static JsonObject Breadcrumbs(params (string Path, string Name)[] pages) => new()
    {
        ["@context"] = "https://schema.org",
        ["@type"] = "BreadcrumbList",
        ["itemListElement"] = new JsonArray([.. pages.Prepend(("/", "RITE")).Select((page, index) => new JsonObject
        {
            ["@type"] = "ListItem",
            ["position"] = index + 1,
            ["name"] = page.Item2,
            ["item"] = Site + page.Item1
        })])
    };

    private static async Task<IResult> SitemapAsync(RiteDbContext db, CancellationToken cancellationToken)
    {
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var changed = await db.ContentDocuments.AsNoTracking().ToDictionaryAsync(d => d.Surface, d => d.UpdatedAt, cancellationToken);
        var content = await SeoContent.LoadAsync(db, ["schools"], cancellationToken);

        XElement Entry(string path, string[] surfaces)
        {
            // Only real dates: search engines stop trusting the others
            var dates = surfaces.Where(changed.ContainsKey).Select(s => changed[s]).ToList();
            return new XElement(ns + "url",
                new XElement(ns + "loc", Site + path),
                dates.Count == 0 ? null : new XElement(ns + "lastmod", dates.Max().UtcDateTime.ToString("yyyy-MM-dd")));
        }

        var urls = SeoPages.All.Where(p => p.Indexed).Select(p => Entry(p.Path, p.Surfaces))
            .Concat(content.Items("schools").Select(s => Entry(SeoContent.SchoolPath(s), ["schools"])));
        var xml = new XElement(ns + "urlset", urls);
        return Results.Text($"<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n{xml}\n", "application/xml", Encoding.UTF8);
    }

    [GeneratedRegex("<title>.*?</title>", RegexOptions.Singleline)]
    private static partial Regex TitleElement();
}
