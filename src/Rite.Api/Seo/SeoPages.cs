namespace Rite.Api.Seo;

// A page of the site. Title is the id of its wording in src/Rite.Web/src/copy.json; an
// indexed page has seo.<Key>.title and seo.<Key>.description there. Surfaces is the content
// its text comes from (also its "last changed" date in the sitemap).
public sealed record SeoPage(string Path, string Key, bool Indexed, string Title, params string[] Surfaces);

// The addresses in src/Rite.Web/src/App.jsx. An address missing here still opens, but as
// "404 not found", so SeoTests compares the two lists.
public static class SeoPages
{
    public static readonly SeoPage[] All =
    [
        Public("home", "impact", "stories"),
        Public("about", "program-cycle", "impact"),
        Public("participate", "faq", "stories"),
        Public("community", "stories", "resources"),
        Public("history", "timeline"),
        Public("stories", "stories"),
        Public("alumni"),
        Public("schools", "schools"),
        Public("resources", "resources"),
        Public("faq", "faq"),
        Public("impact", "impact"),
        Public("training"),
        Public("guide", "guide"),
        Private("/register", "sections.registerTitle"),
        Private("/login", "sections.loginTitle"),
        Private("/account", "sections.accountTitle"),
        Private("/coordinator", "sections.coordinatorTitle"),
        Private("/edit", "cms.title"),
        Private("/board", "board.title"),
        Private("/feedback", "feedback.title"),
        Private("/feedback/inbox", "feedback.title")
    ];

    public static SeoPage? Find(string path) => All.FirstOrDefault(p => p.Path == path);

    private static SeoPage Public(string key, params string[] surfaces) =>
        new(key == "home" ? "/" : $"/{key}", key, true, $"seo.{key}.title", surfaces);

    private static SeoPage Private(string path, string title) => new(path, path[1..], false, title);
}
