using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Text.Unicode;
using static Rite.Api.Seo.SeoContent;

namespace Rite.Api.Seo;

// The text of a public page as plain HTML, for search engines, link previews and browsers
// that haven't started the app yet. The app replaces it. It must say what the page in
// src/Rite.Web/src/pages says, never more: search engines treat a difference as cheating.
// Leave out people's profiles and shared memories; the Alumni page names nobody here.
public sealed partial class SeoBody(SeoContent content)
{
    private static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);

    // src/Rite.Web/src/components/SubNav.jsx, without the private message board
    private static readonly (string Name, (string Path, string Name)[] Pages)[] Menu =
    [
        ("about", [("/about", "about"), ("/history", "history"), ("/impact", "impact"), ("/faq", "faq")]),
        ("participate", [("/participate", "participate"), ("/schools", "schools")]),
        ("community",
        [
            ("/community", "community"), ("/alumni", "directory"), ("/stories", "stories"),
            ("/resources", "resources"), ("/training", "training")
        ])
    ];

    private readonly StringBuilder _html = new();

    public static string Encode(string text) => Encoder.Encode(text);

    public string Page(SeoPage page)
    {
        Start(page.Path);
        if (page.Key == "home")
        {
            Home();
        }
        else
        {
            _html.Append("<section class=\"section\">");
            Inner(page);
            _html.Append("</section>");
        }
        return End();
    }

    public string School(JsonNode school)
    {
        Start("/schools");
        _html.Append("<section class=\"section\">");
        Link("/schools", T("labels.backToSchools"), "button ghost");
        Heading(1, English(school["name"]), "section-title");
        Lede(English(school["place"]));
        SchoolText(school);
        _html.Append("</section>");
        return End();
    }

    private void Home()
    {
        _html.Append("<section class=\"hero\"><div class=\"hero-inner\"><div>");
        Paragraph(T("motto"), "eyebrow");
        Heading(1, T("heroTitle"), null);
        Paragraph(T("heroBody"));
        _html.Append("<div class=\"hero-actions\">");
        Link("/about", T("heroPrimary"), "button gold");
        Link("/stories", T("heroSecondary"), "button outline");
        _html.Append("</div></div><div class=\"hero-panel\"><img src=\"/assets/RITE-Hero-Graphic.jpg\" width=\"1200\" height=\"675\" fetchpriority=\"high\" alt=\"")
            .Append(Encode(T("areasAlt"))).Append("\"></div></div></section><section class=\"section\">");
        Heading(2, T("audience.cardsTitle"), "section-title");
        Lede(T("audience.cardsIntro"));
        _html.Append("<div class=\"card-grid\">");
        foreach (var (key, path, band) in new[] { ("recruit", "/participate", "gold"), ("alumni", "/community", "royal"), ("active", "/resources", "turquoise") })
        {
            _html.Append("<article class=\"card ").Append(band).Append("\">");
            Heading(3, T($"audience.{key}Title"));
            Paragraph(T($"audience.{key}Body"));
            Link(path, T($"audience.{key}Cta"), "button ghost");
            _html.Append("</article>");
        }
        _html.Append("</div></section><section class=\"section\">");
        Heading(2, T("sections.impactTitle"), "section-title");
        Lede(T("sections.impactIntro"));
        Impact(4);
        _html.Append("</section><section class=\"section\">");
        Heading(2, T("sections.storiesTitle"), "section-title");
        Stories(content.Items("stories").Take(3));
        _html.Append("</section>");
    }

    private void Inner(SeoPage page)
    {
        var (title, intro) = page.Key switch
        {
            "about" or "participate" or "community" => ($"{page.Key}.landingTitle", $"{page.Key}.landingIntro"),
            "training" or "guide" => ($"{page.Key}.title", $"{page.Key}.intro"),
            "alumni" => ("sections.directoryTitle", "sections.directoryIntro"),
            _ => ($"sections.{page.Key}Title", $"sections.{page.Key}Intro")
        };
        Heading(1, T(title), "section-title");
        Lede(T(intro));
        SubMenu(page.Path);

        switch (page.Key)
        {
            case "about":
                Section("about.whyTitle", "about.whyBody");
                Section("about.howTitle", "about.howIntro");
                foreach (var phase in content.Items("program-cycle"))
                {
                    Timeline(English(phase["period"]), English(phase["title"]), English(phase["body"]), 3);
                }
                Section("sections.impactTitle", "sections.impactIntro");
                Impact();
                Link("/history", T("about.seeFullHistory"), "button ghost");
                Link("/faq", T("about.seeFaq"), "button ghost");
                break;
            case "participate":
                Section("participate.teacherTitle", "participate.teacherBody");
                Section("participate.hostTitle", "participate.hostBody");
                Heading(3, T("participate.hostFaqTitle"));
                Questions(content.Items("faq").Where(f => English(f["category"]) == "host"), 4);
                Section("participate.volunteerTitle", "participate.volunteerBody");
                Link("/schools", T("participate.seeSchools"), "button ghost");
                Section("participate.storiesTitle", "participate.storiesIntro");
                Stories(content.Items("stories").Where(s => IsFor(s, "recruiting")));
                Link("/stories", T("participate.seeAllStories"), "button ghost");
                break;
            case "community":
                Section("community.cohortTitle", "community.cohortBody");
                Heading(2, T("sections.storiesTitle"));
                Stories(content.Items("stories").Where(s => IsFor(s, "alumni") || IsFor(s, "active")));
                Link("/alumni", T("community.directoryCta"), "button ghost");
                Section("community.currentTitle", "community.currentBody");
                Resources(content.Items("resources").Where(r => IsFor(r, "active")), 3);
                Link("/resources", T("community.resourcesCta"), "button ghost");
                break;
            case "history":
                foreach (var milestone in content.Items("timeline").OrderBy(m => FirstYear(English(m["year"]))))
                {
                    Timeline(English(milestone["year"]), English(milestone["title"]), English(milestone["body"]), 2);
                }
                break;
            case "stories":
                Stories(content.Items("stories"));
                break;
            case "schools":
                _html.Append("<div class=\"card-grid\">");
                foreach (var school in content.Items("schools"))
                {
                    _html.Append("<article class=\"card\">");
                    Heading(2, English(school["name"]));
                    Paragraph(English(school["place"]), "meta");
                    SchoolText(school);
                    Link(SchoolPath(school), T("labels.viewProfile"), "button ghost");
                    _html.Append("</article>");
                }
                _html.Append("</div>");
                break;
            case "resources":
                Resources(content.Items("resources"), 2);
                break;
            case "faq":
                Questions(content.Items("faq"), 2);
                break;
            case "impact":
                Impact();
                break;
            case "training":
                Training();
                break;
            case "guide":
                Guide();
                break;
        }
    }

    private void Training()
    {
        Link("/guide", T("training.start"), "button gold");
        Heading(2, T("training.groupsTitle"), "form-title");
        _html.Append("<div class=\"resource-grid\">");
        foreach (var name in new[] { "teacher", "host", "leader" })
        {
            _html.Append("<article class=\"card royal\">");
            Heading(3, T($"guide.audiences.{name}"));
            Paragraph(T($"training.{name}Body"));
            Link($"/assets/training/RITE-handout-{name}.pdf", $"{T("training.handout")}: {T($"guide.audiences.{name}")}", "button ghost");
            _html.Append("</article>");
        }
        _html.Append("</div>");
        Heading(2, T("training.presentTitle"), "form-title");
        Heading(3, T("training.slidesTitle"));
        Paragraph(T("training.slidesBody"));
        Link("/assets/training/RITE-site-tour.pptx", T("training.slides"), "button gold");
    }

    // The part everyone sees when the page opens
    private void Guide()
    {
        Heading(2, T("guide.audiences.everyone"), "form-title");
        foreach (var topic in content.Items("guide").Where(g => English(g["audience"]) == "everyone"))
        {
            Heading(3, English(topic["title"]));
            _html.Append("<ol>");
            foreach (var step in English(topic["steps"]).Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                _html.Append("<li>").Append(Encode(WithButtonNames(step))).Append("</li>");
            }
            _html.Append("</ol>");
            Paragraph(WithButtonNames(English(topic["tip"])));
        }
    }

    // "Click {labels.signIn}": see guideParts in src/Rite.Web/src/lib/guide.js
    private string WithButtonNames(string step) => ButtonName().Replace(step, m => T(m.Groups[1].Value));

    private void Stories(IEnumerable<JsonNode> stories)
    {
        _html.Append("<div class=\"card-grid\">");
        foreach (var story in stories)
        {
            _html.Append("<article class=\"card\">");
            Paragraph($"{English(story["tag"])} · {English(story["year"])}", "meta");
            Heading(3, English(story["title"]));
            Paragraph(English(story["excerpt"]));
            Paragraph($"{English(story["author"])} · {English(story["role"])}", "meta");
            _html.Append("</article>");
        }
        _html.Append("</div>");
    }

    private void Impact(int limit = int.MaxValue)
    {
        _html.Append("<div class=\"stats-grid\">");
        foreach (var metric in content.Items("impact").Take(limit))
        {
            _html.Append("<div class=\"stat-card\">");
            Paragraph(English(metric["value"]), "stat-number");
            Paragraph(English(metric["label"]), "stat-label");
            Paragraph(English(metric["asOf"]), "stat-asof");
            _html.Append("</div>");
        }
        _html.Append("</div>");
    }

    private void Questions(IEnumerable<JsonNode> faqs, int level)
    {
        _html.Append("<div class=\"faq-list\">");
        foreach (var faq in faqs)
        {
            _html.Append("<article class=\"faq-item\">");
            Heading(level, English(faq["question"]));
            Paragraph(English(faq["answer"]));
            _html.Append("</article>");
        }
        _html.Append("</div>");
    }

    private void Resources(IEnumerable<JsonNode> resources, int level)
    {
        _html.Append("<div class=\"resource-grid\">");
        foreach (var resource in resources)
        {
            _html.Append("<article class=\"card royal\">");
            Heading(level, English(resource["title"]));
            Paragraph(English(resource["body"]));
            _html.Append("</article>");
        }
        _html.Append("</div>");
    }

    private void Timeline(string when, string title, string body, int level)
    {
        _html.Append("<article class=\"timeline-card\">");
        Paragraph(when, "timeline-year");
        _html.Append("<div>");
        Heading(level, title);
        Paragraph(body);
        _html.Append("</div></article>");
    }

    private void SchoolText(JsonNode school)
    {
        Paragraph(English(school["desc"]));
        Paragraph($"{T("labels.partnerSince")} {English(school["since"])}");
        Paragraph($"{T("labels.teachersHosted")}: {English(school["hosted"])}");
    }

    private void Start(string path)
    {
        _html.Append("<div class=\"app-shell\" data-server-page><header class=\"site-header\"><div class=\"header-inner\">")
            .Append("<a class=\"brand\" href=\"/\"><img src=\"/assets/WestWichitaRotary.png\" alt=\"Rotary Club of West Wichita\">")
            .Append("<div class=\"brand-mark\"><span class=\"brand-title\">RITE</span><span class=\"brand-subtitle\">")
            .Append(Encode(T("siteSub"))).Append("</span></div></a><nav class=\"nav\" aria-label=\"Primary\">");
        foreach (var (name, pages) in Menu)
        {
            Link(pages[0].Path, T($"nav.{name}"), pages.Any(p => p.Path == path) ? "nav-button active" : "nav-button");
        }
        _html.Append("</nav><div class=\"header-actions\">");
        Link("/login", T("labels.signIn"), "button ghost");
        Link("/register", T("labels.register"), "button gold");
        _html.Append("</div></div></header><main>");
    }

    private string End()
    {
        _html.Append("</main><footer class=\"footer\"><div class=\"footer-inner\"><div>");
        Paragraph(T("footerTitle"));
        Paragraph(T("footerSub"));
        _html.Append("</div><div class=\"footer-links\">");
        Link("/guide", T("guide.link"));
        Link("/feedback", T("feedback.link"));
        return _html.Append("</div></div></footer></div>").ToString();
    }

    private void SubMenu(string path)
    {
        var pages = Menu.FirstOrDefault(m => m.Pages.Any(p => p.Path == path)).Pages;
        if (pages is null)
        {
            return;
        }
        _html.Append("<nav class=\"child-nav\" aria-label=\"").Append(Encode(T("audience.subnavLabel"))).Append("\">");
        foreach (var page in pages)
        {
            Link(page.Path, T($"nav.{page.Name}"), page.Path == path ? "child-nav-button active" : "child-nav-button");
        }
        _html.Append("</nav>");
    }

    private void Section(string titleId, string bodyId)
    {
        Heading(2, T(titleId));
        Paragraph(T(bodyId));
    }

    private void Heading(int level, string text, string? style = "card-title") => Element($"h{level}", text, style);

    private void Lede(string text) => Paragraph(text, "section-lede");

    private void Paragraph(string text, string? style = null) => Element("p", text, style);

    private void Element(string tag, string text, string? style)
    {
        if (text.Length > 0)
        {
            _html.Append('<').Append(tag).Append(style is null ? "" : $" class=\"{style}\"").Append('>')
                .Append(Encode(text)).Append("</").Append(tag).Append('>');
        }
    }

    private void Link(string path, string text, string? style = null) =>
        _html.Append("<a").Append(style is null ? "" : $" class=\"{style}\"").Append(" href=\"").Append(Encode(path)).Append("\">")
            .Append(Encode(text)).Append("</a> ");

    private string T(string id) => content.Text(id);

    private static bool IsFor(JsonNode item, string audience) =>
        item["audiences"] is JsonArray audiences && audiences.Any(a => English(a) == audience);

    private static int FirstYear(string text) =>
        int.TryParse(LeadingNumber().Match(text).Value, CultureInfo.InvariantCulture, out var year) ? year : int.MaxValue;

    [GeneratedRegex(@"\{([\w-]+(?:\.[\w-]+)+)\}")]
    private static partial Regex ButtonName();

    [GeneratedRegex(@"^\d{1,4}")]
    private static partial Regex LeadingNumber();
}
