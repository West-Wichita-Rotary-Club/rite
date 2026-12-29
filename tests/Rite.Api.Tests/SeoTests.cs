using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Rite.Api.Data;
using Rite.Api.Seo;
using Xunit;

namespace Rite.Api.Tests;

public sealed class SeoTests : IDisposable
{
    private readonly RiteApiFactory _factory = new();
    private readonly HttpClient _client;

    public SeoTests() => _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Public_pages_each_have_their_own_title_description_and_text()
    {
        var titles = new HashSet<string>();
        var descriptions = new HashSet<string>();
        foreach (var page in SeoPages.All.Where(p => p.Indexed))
        {
            var response = await _client.GetAsync(page.Path);
            var html = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.Contains("X-Robots-Tag"), page.Path);
            Assert.DoesNotContain("noindex", html);
            Assert.True(titles.Add(Match(html, "<title>(.+?)</title>")), page.Path);
            Assert.True(descriptions.Add(Match(html, "<meta name=\"description\" content=\"(.+?)\">")), page.Path);
            Assert.Equal(SeoEndpoints.Site + page.Path, Match(html, "<link rel=\"canonical\" href=\"(.+?)\">"));
            Assert.Single(Regex.Matches(html, "<h1"));
            Assert.Contains("og:image", html);
            Assert.Contains("type=\"module\"", html);
        }
    }

    [Theory]
    [InlineData("/login")]
    [InlineData("/account")]
    [InlineData("/board")]
    [InlineData("/board/some-topic")]
    [InlineData("/feedback/inbox")]
    [InlineData("/alumni/armida-hight")]
    public async Task Private_and_personal_pages_open_but_stay_out_of_search(string path)
    {
        var response = await _client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("noindex", response.Headers.GetValues("X-Robots-Tag").Single());
        Assert.Contains("<meta name=\"robots\" content=\"noindex\">", html);
        Assert.Contains("<div id=\"root\"></div>", html);
        Assert.DoesNotContain("Hight", html);
    }

    [Theory]
    [InlineData("/no-such-page")]
    [InlineData("/alumni/nobody")]
    [InlineData("/schools/nowhere")]
    [InlineData("/faq/extra")]
    public async Task Unknown_pages_are_not_found_but_still_open_the_app(string path)
    {
        var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("<div id=\"root\"></div>", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Alumni_page_text_names_nobody()
    {
        var html = await _client.GetStringAsync("/alumni");
        var alumni = JsonNode.Parse(await _client.GetStringAsync("/api/alumni"))!;

        Assert.All(alumni["profiles"]!.AsArray(), p => Assert.DoesNotContain(p!["name"]!.GetValue<string>(), html));
    }

    [Fact]
    public async Task Sitemap_lists_only_pages_that_open_and_may_be_indexed()
    {
        var sitemap = XDocument.Parse(await _client.GetStringAsync("/sitemap.xml"));
        var paths = sitemap.Descendants().Where(e => e.Name.LocalName == "loc")
            .Select(e => e.Value[SeoEndpoints.Site.Length..]).ToList();

        Assert.Contains("/", paths);
        Assert.Contains("/schools/school-escuela-normal-superior-de-mendoza", paths);
        Assert.DoesNotContain(paths, p => p.StartsWith("/alumni/"));
        foreach (var path in paths)
        {
            var response = await _client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.Contains("X-Robots-Tag"), path);
        }
        Assert.Contains($"Sitemap: {SeoEndpoints.Site}/sitemap.xml", await _client.GetStringAsync("/robots.txt"));
    }

    [Fact]
    public async Task Changes_made_on_the_site_are_used_and_cannot_add_html()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RiteDbContext>();
            (await db.ContentDocuments.FindAsync("site-text"))!.Json =
                """{"items":[{"id":"seo.faq.title","text":{"en":"New </title> title","es":""}}]}""";
            (await db.ContentDocuments.FindAsync("faq"))!.Json =
                """{"faqs":[{"id":"x","category":"general","question":{"en":"Safe?"},"answer":{"en":"</script><script>alert(1)</script>"}}]}""";
            await db.SaveChangesAsync();
        }

        var html = await _client.GetStringAsync("/faq");

        Assert.Contains("<title>New &lt;/title&gt; title</title>", html);
        Assert.DoesNotContain("<script>alert", html);
        var data = Regex.Matches(html, "<script type=\"application/ld\\+json\">(.+?)</script>")
            .Select(m => JsonDocument.Parse(m.Groups[1].Value).RootElement).ToList();
        var faq = data.Single(d => d.GetProperty("@type").GetString() == "FAQPage");
        Assert.Equal("Safe?", faq.GetProperty("mainEntity")[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task Guide_text_uses_the_real_button_names() =>
        Assert.DoesNotMatch(@"\{\w+\.\w+\}", await _client.GetStringAsync("/guide"));

    [Fact]
    public async Task Other_spellings_of_an_address_point_to_the_main_one()
    {
        Assert.Contains($"href=\"{SeoEndpoints.Site}/faq\"", await _client.GetStringAsync("/FAQ/?utm_source=x"));
        var old = await _client.GetAsync("/index.html");
        Assert.Equal(HttpStatusCode.MovedPermanently, old.StatusCode);
        Assert.Equal("/", old.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Api_answers_are_not_search_results() =>
        Assert.Equal("noindex", (await _client.GetAsync("/api/alumni")).Headers.GetValues("X-Robots-Tag").Single());

    [Fact]
    public async Task Missing_files_are_not_found_and_pages_answer_head_requests()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/missing.png")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(new(HttpMethod.Head, "/faq"))).StatusCode);
    }

    [Fact]
    public void Every_address_of_the_app_is_listed()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder!.FullName, "Rite.slnx")))
        {
            folder = folder.Parent;
        }
        var app = File.ReadAllText(Path.Combine(folder.FullName, "src", "Rite.Web", "src", "App.jsx"));
        var paths = Regex.Matches(app, "path=\"([^\"*]+)\"").Select(m => $"/{m.Groups[1].Value}")
            .Where(p => !p.Contains(':')).Append("/").Order();

        Assert.Equal(paths, SeoPages.All.Select(p => p.Path).Order());
    }

    [Theory]
    [InlineData("Colegio José María", "/schools/school-colegio-jose-maria")]
    [InlineData(" A & B (Panamá) ", "/schools/school-a-b-panama")]
    public void School_address_matches_the_app(string name, string path) =>
        Assert.Equal(path, SeoContent.SchoolPath(new JsonObject { ["type"] = "school", ["name"] = name }));

    private static string Match(string html, string pattern)
    {
        var match = Regex.Match(html, pattern);
        Assert.True(match.Success, pattern);
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }
}
