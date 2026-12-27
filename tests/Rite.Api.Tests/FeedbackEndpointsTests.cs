using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rite.Api.Data;
using Xunit;

namespace Rite.Api.Tests;

public sealed class FeedbackEndpointsTests : IDisposable
{
    private const string Path = "/api/feedback";
    private readonly RiteApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private async Task<HttpClient> SignedInAsync(bool coordinator)
    {
        var client = _factory.CreateClient();
        var email = $"{(coordinator ? "lead" : "member")}@example.com";
        (await client.PostAsJsonAsync("/api/account/register", new { email, password = "correct-horse", name = "Pat" }))
            .EnsureSuccessStatusCode();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RiteDbContext>();
        (await db.Accounts.SingleAsync(a => a.Email == email)).IsCoordinator = coordinator;
        await db.SaveChangesAsync();
        return client;
    }

    private static object Message(string? message = "The page is blank", string? kind = "problem", string? email = "ana@example.com",
        string? page = "/history", string? website = null) =>
        new { kind, message, email, page, language = "es", website };

    private static async Task<List<JsonElement>> InboxAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>(Path)).EnumerateArray().ToList();

    [Fact]
    public async Task A_visitor_sends_feedback_and_a_coordinator_reads_it()
    {
        var visitor = _factory.CreateClient();
        visitor.DefaultRequestHeaders.UserAgent.ParseAdd("TestBrowser/1.0");
        Assert.Equal(HttpStatusCode.OK, (await visitor.PostAsJsonAsync(Path, Message(" The page is blank "))).StatusCode);

        var lead = await SignedInAsync(coordinator: true);
        var item = Assert.Single(await InboxAsync(lead));
        Assert.Equal("problem", item.GetProperty("kind").GetString());
        Assert.Equal("new", item.GetProperty("status").GetString());
        Assert.Equal("The page is blank", item.GetProperty("message").GetString());
        Assert.Equal("ana@example.com", item.GetProperty("email").GetString());
        Assert.Equal("/history", item.GetProperty("page").GetString());
        Assert.Equal("es", item.GetProperty("language").GetString());
        Assert.Equal("TestBrowser/1.0", item.GetProperty("browser").GetString());
    }

    [Fact]
    public async Task Only_coordinators_can_read_or_change_the_inbox()
    {
        await _factory.CreateClient().PostAsJsonAsync(Path, Message());
        foreach (var (client, expected) in new[]
        {
            (_factory.CreateClient(), HttpStatusCode.Unauthorized),
            (await SignedInAsync(coordinator: false), HttpStatusCode.Forbidden)
        })
        {
            Assert.Equal(expected, (await client.GetAsync(Path)).StatusCode);
            Assert.Equal(expected, (await client.PostAsJsonAsync($"{Path}/1/status", new { status = "done" })).StatusCode);
            Assert.Equal(expected, (await client.DeleteAsync($"{Path}/1")).StatusCode);
        }
    }

    [Fact]
    public async Task New_feedback_is_counted_until_a_coordinator_handles_it()
    {
        var visitor = _factory.CreateClient();
        await visitor.PostAsJsonAsync(Path, Message());
        await visitor.PostAsJsonAsync(Path, Message(kind: "idea", email: ""));
        var lead = await SignedInAsync(coordinator: true);
        async Task<int> NewAsync() => (await lead.GetFromJsonAsync<JsonElement>("/api/board/unread"))
            .GetProperty("newFeedback").GetInt32();
        Assert.Equal(2, await NewAsync());

        var items = await InboxAsync(lead);
        Assert.Equal("idea", items[0].GetProperty("kind").GetString());
        var first = $"{Path}/{items[0].GetProperty("id").GetInt64()}";
        var second = $"{Path}/{items[1].GetProperty("id").GetInt64()}";
        Assert.Equal(HttpStatusCode.OK, (await lead.PostAsJsonAsync($"{first}/status", new { status = "inprogress" })).StatusCode);
        Assert.Equal(1, await NewAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await lead.PostAsJsonAsync($"{first}/status", new { status = "lost" })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await lead.DeleteAsync(second)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await lead.DeleteAsync(second)).StatusCode);
        Assert.Equal("inprogress", Assert.Single(await InboxAsync(lead)).GetProperty("status").GetString());
        Assert.Equal(0, await NewAsync());
    }

    [Theory]
    [InlineData(" ", "problem", "")]
    [InlineData(null, "problem", "")]
    [InlineData("text", "praise", "")]
    [InlineData("text", null, "")]
    [InlineData("text", "idea", "not an address")]
    [InlineData("text", "idea", "a@b.com\nBcc: c@d.com")]
    public async Task Incomplete_feedback_is_refused(string? message, string? kind, string email)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync(Path, Message(message, kind, email));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Long_messages_are_refused_and_odd_pages_ignored()
    {
        var visitor = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest,
            (await visitor.PostAsJsonAsync(Path, Message(new string('x', 5001)))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await visitor.PostAsJsonAsync(Path, Message(page: "https://elsewhere.example"))).StatusCode);
        var item = Assert.Single(await InboxAsync(await SignedInAsync(coordinator: true)));
        Assert.Equal("", item.GetProperty("page").GetString());
    }

    [Fact]
    public async Task A_program_that_fills_in_the_hidden_field_is_ignored()
    {
        Assert.Equal(HttpStatusCode.OK,
            (await _factory.CreateClient().PostAsJsonAsync(Path, Message(website: "https://spam.example"))).StatusCode);
        Assert.Empty(await InboxAsync(await SignedInAsync(coordinator: true)));
    }

    [Fact]
    public async Task Sending_is_limited_per_visitor()
    {
        using var limited = _factory.WithWebHostBuilder(builder => builder.UseSetting("FeedbackLimit:Messages", "2"));
        async Task<HttpStatusCode> SendAsync(string address)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, Path) { Content = JsonContent.Create(Message()) };
            request.Headers.Add("CF-Connecting-IP", address);
            return (await limited.CreateClient().SendAsync(request)).StatusCode;
        }
        Assert.Equal(HttpStatusCode.OK, await SendAsync("192.0.2.1"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync("192.0.2.1"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await SendAsync("192.0.2.1"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync("192.0.2.2"));
    }
}
