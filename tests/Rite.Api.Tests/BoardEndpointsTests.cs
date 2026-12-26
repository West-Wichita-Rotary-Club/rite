using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rite.Api.Data;
using Xunit;

namespace Rite.Api.Tests;

public sealed class BoardEndpointsTests : IDisposable
{
    private readonly RiteApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private async Task<HttpClient> ClientAsync(string name, BoardAccess access = BoardAccess.Member, bool coordinator = false)
    {
        var client = _factory.CreateClient();
        (await client.PostAsJsonAsync("/api/account/register",
            new { email = Email(name), password = "correct-horse", name })).EnsureSuccessStatusCode();
        await UpdateAsync(name, account =>
        {
            account.BoardAccess = access;
            account.IsCoordinator = coordinator;
        });
        return client;
    }

    private static string Email(string name) => $"{name.ToLowerInvariant()}@example.com";

    private async Task UpdateAsync(string name, Action<Account> update)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RiteDbContext>();
        update(await db.Accounts.SingleAsync(a => a.Email == Email(name)));
        await db.SaveChangesAsync();
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, string path) =>
        await client.GetFromJsonAsync<JsonElement>($"/api/board/{path}");

    private static async Task<HttpStatusCode> PostAsync(HttpClient client, string path, object? body = null) =>
        (await client.PostAsJsonAsync($"/api/board/{path}", body ?? new { })).StatusCode;

    private static async Task<int> UnreadAsync(HttpClient client) =>
        (await GetAsync(client, "unread")).GetProperty("unread").GetInt32();

    private static async Task<long> StartAsync(HttpClient client, string title = "Lesson ideas", string text = "What worked?")
    {
        var response = await client.PostAsJsonAsync("/api/board/topics", new { title, text });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
    }

    private static async Task<List<JsonElement>> PostsAsync(HttpClient client, long topic) =>
        (await GetAsync(client, $"topics/{topic}")).GetProperty("posts").EnumerateArray().ToList();

    private static long Id(JsonElement element) => element.GetProperty("id").GetInt64();

    private static string? Text(JsonElement post) => post.GetProperty("text").GetString();

    [Theory]
    [InlineData(BoardAccess.None)]
    [InlineData(BoardAccess.Requested)]
    public async Task Only_members_a_coordinator_let_in_can_use_the_board(BoardAccess access)
    {
        var member = await ClientAsync("Mia");
        var topic = await StartAsync(member);
        var outsider = await ClientAsync("Oli", access);
        var post = Id((await PostsAsync(member, topic))[0]);

        foreach (var path in new[] { "unread", "topics", $"topics/{topic}", "reports" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync($"/api/board/{path}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync($"/api/board/{path}")).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(outsider, "topics", new { title = "x", text = "x" }));
        Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(outsider, $"topics/{topic}/posts", new { text = "x" }));

        foreach (var action in new[] { "keep", "remove", "restore" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, await PostAsync(member, $"posts/{post}/{action}"));
        }
        await UpdateAsync("Mia", account => account.IsActive = false);
        Assert.Equal(HttpStatusCode.Unauthorized, (await member.GetAsync("/api/board/topics")).StatusCode);
    }

    [Fact]
    public async Task A_member_asks_to_join_and_starts_with_nothing_unread()
    {
        var lead = await ClientAsync("Lead", coordinator: true);
        await StartAsync(lead);
        var eva = await ClientAsync("Eva", BoardAccess.None);

        Assert.Equal(HttpStatusCode.OK, await PostAsync(eva, "join"));
        Assert.Equal(1, (await GetAsync(lead, "unread")).GetProperty("toLetIn").GetInt32());
        var users = await lead.GetFromJsonAsync<JsonElement>("/api/account/users");
        var user = users.EnumerateArray().Single(u => u.GetProperty("email").GetString() == Email("Eva"));
        Assert.Equal("requested", user.GetProperty("boardAccess").GetString());

        var path = $"/api/account/users/{user.GetProperty("id").GetString()}";
        Assert.Equal(HttpStatusCode.Forbidden, (await eva.PostAsync($"{path}/make-board-member", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await lead.PostAsync($"{path}/make-board-member", null)).StatusCode);
        Assert.Equal(0, await UnreadAsync(eva));
        await StartAsync(lead, "Another");
        Assert.Equal(1, await UnreadAsync(eva));

        // Approving again must not mark new messages as read
        await lead.PostAsync($"{path}/make-board-member", null);
        Assert.Equal(1, await UnreadAsync(eva));

        Assert.Equal(HttpStatusCode.OK, (await lead.PostAsync($"{path}/remove-board-member", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await eva.GetAsync("/api/board/topics")).StatusCode);
    }

    [Fact]
    public async Task Access_cannot_be_taken_through_registration_or_the_profile()
    {
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/account/register",
            new { email = "sly@example.com", password = "correct-horse", name = "Sly", boardAccess = "member" });
        await client.PutAsJsonAsync("/api/account/me", new { boardAccess = 2 });
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/board/topics")).StatusCode);
    }

    [Fact]
    public async Task A_name_is_needed_to_join_and_to_post()
    {
        var client = await ClientAsync("Noname", BoardAccess.None);
        await UpdateAsync("Noname", account => account.Name = " ");
        Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(client, "join"));
        await UpdateAsync("Noname", account => account.BoardAccess = BoardAccess.Member);
        Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(client, "topics", new { title = "x", text = "x" }));
    }

    [Fact]
    public async Task Unread_counts_other_peoples_messages_until_they_are_read()
    {
        var ana = await ClientAsync("Ana");
        var ben = await ClientAsync("Ben");
        var topic = await StartAsync(ana);
        var other = await StartAsync(ana, "Second");
        await PostAsync(ana, $"topics/{topic}/posts", new { text = "More" });

        Assert.Equal(0, await UnreadAsync(ana));
        Assert.Equal(3, await UnreadAsync(ben));
        var posts = await PostsAsync(ben, topic);
        Assert.Equal(3, await UnreadAsync(ben));

        Assert.Equal(HttpStatusCode.OK, await PostAsync(ben, $"topics/{topic}/read", new { postId = Id(posts[1]) }));
        Assert.Equal(1, await UnreadAsync(ben));
        // An older tab must not make read messages unread again
        await PostAsync(ben, $"topics/{topic}/read", new { postId = Id(posts[0]) });
        Assert.Equal(1, await UnreadAsync(ben));
        Assert.Equal(HttpStatusCode.NotFound, await PostAsync(ben, $"topics/{topic}/read", new { postId = 999_999 }));

        var listed = (await GetAsync(ben, "topics")).GetProperty("topics").EnumerateArray()
            .ToDictionary(Id, t => t.GetProperty("unread").GetInt32());
        Assert.Equal(0, listed[topic]);
        Assert.Equal(1, listed[other]);

        await PostAsync(ben, "read-all");
        Assert.Equal(0, await UnreadAsync(ben));
        await PostAsync(ana, $"topics/{topic}/posts", new { text = "Again" });
        Assert.Equal(1, await UnreadAsync(ben));
    }

    [Fact]
    public async Task Topics_with_the_latest_message_come_first_and_come_in_pages()
    {
        var ana = await ClientAsync("Ana");
        var first = await StartAsync(ana, "First");
        for (var i = 0; i < 30; i++)
        {
            await StartAsync(ana, $"Topic {i}");
        }
        await PostAsync(ana, $"topics/{first}/posts", new { text = "Bump" });

        var page = await GetAsync(ana, "topics");
        Assert.Equal(first, Id(page.GetProperty("topics")[0]));
        Assert.Equal(1, page.GetProperty("topics")[0].GetProperty("replies").GetInt32());
        Assert.Equal(30, page.GetProperty("topics").GetArrayLength());
        var rest = await GetAsync(ana, $"topics?before={page.GetProperty("next").GetInt64()}");
        Assert.Equal("Topic 0", Assert.Single(rest.GetProperty("topics").EnumerateArray()).GetProperty("title").GetString());
        Assert.Equal(JsonValueKind.Null, rest.GetProperty("next").ValueKind);
    }

    [Fact]
    public async Task A_long_topic_shows_its_latest_messages_and_then_earlier_ones()
    {
        var ana = await ClientAsync("Ana");
        var topic = await StartAsync(ana);
        for (var i = 1; i <= 55; i++)
        {
            await PostAsync(ana, $"topics/{topic}/posts", new { text = $"Reply {i}" });
        }
        var latest = await GetAsync(ana, $"topics/{topic}");
        Assert.True(latest.GetProperty("hasEarlier").GetBoolean());
        Assert.Equal("Reply 55", Text(latest.GetProperty("posts")[49]));
        var earlier = await GetAsync(ana, $"topics/{topic}?before={Id(latest.GetProperty("posts")[0])}");
        Assert.False(earlier.GetProperty("hasEarlier").GetBoolean());
        Assert.Equal(6, earlier.GetProperty("posts").GetArrayLength());
    }

    [Fact]
    public async Task Members_see_names_but_never_email_addresses()
    {
        var ana = await ClientAsync("Ana");
        var lead = await ClientAsync("Lead", coordinator: true);
        var topic = await StartAsync(ana);
        await PostAsync(lead, $"posts/{Id((await PostsAsync(ana, topic))[0])}/report", new { reason = "Check" });
        foreach (var path in new[] { "topics", $"topics/{topic}", "reports" })
        {
            var json = await lead.GetStringAsync($"/api/board/{path}");
            Assert.Contains("Ana", json);
            Assert.DoesNotContain("@example.com", json);
        }
    }

    [Fact]
    public async Task Only_the_author_can_edit_or_delete_a_message()
    {
        var ana = await ClientAsync("Ana");
        var ben = await ClientAsync("Ben");
        var lead = await ClientAsync("Lead", coordinator: true);
        var topic = await StartAsync(ana);
        var post = Id((await PostsAsync(ana, topic))[0]);

        foreach (var other in new[] { ben, lead })
        {
            Assert.Equal(HttpStatusCode.NotFound,
                (await other.PutAsJsonAsync($"/api/board/posts/{post}", new { title = "Mine", text = "Mine" })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/board/posts/{post}")).StatusCode);
        }
        (await ana.PutAsJsonAsync($"/api/board/posts/{post}", new { title = "New title", text = " New text " }))
            .EnsureSuccessStatusCode();
        var changed = await GetAsync(ben, $"topics/{topic}");
        Assert.Equal("New title", changed.GetProperty("title").GetString());
        Assert.Equal("New text", Text(changed.GetProperty("posts")[0]));
        Assert.NotEqual(JsonValueKind.Null, changed.GetProperty("posts")[0].GetProperty("editedAt").ValueKind);
    }

    [Fact]
    public async Task Deleting_erases_the_text_and_keeps_other_peoples_replies()
    {
        var ana = await ClientAsync("Ana");
        var ben = await ClientAsync("Ben");
        var lead = await ClientAsync("Lead", coordinator: true);
        var topic = await StartAsync(ana, text: "Secret");
        await PostAsync(ben, $"topics/{topic}/posts", new { text = "Reply" });
        var post = Id((await PostsAsync(ana, topic))[0]);

        Assert.Equal(HttpStatusCode.OK, (await ana.DeleteAsync($"/api/board/posts/{post}")).StatusCode);
        var posts = await PostsAsync(lead, topic);
        Assert.Equal("deleted", posts[0].GetProperty("state").GetString());
        Assert.Equal("", Text(posts[0]));
        Assert.Equal("Reply", Text(posts[1]));

        var alone = await StartAsync(ana);
        await ana.DeleteAsync($"/api/board/posts/{Id((await PostsAsync(ana, alone))[0])}");
        Assert.Equal(HttpStatusCode.NotFound, (await ana.GetAsync($"/api/board/topics/{alone}")).StatusCode);
    }

    [Fact]
    public async Task A_reported_message_reaches_coordinators_as_it_was()
    {
        var ana = await ClientAsync("Ana");
        var ben = await ClientAsync("Ben");
        var lead = await ClientAsync("Lead", coordinator: true);
        var topic = await StartAsync(ana, text: "Unkind words");
        var post = Id((await PostsAsync(ana, topic))[0]);

        Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(ben, $"posts/{post}/report", new { reason = " " }));
        await PostAsync(ben, $"posts/{post}/report", new { reason = "Unkind" });
        await PostAsync(ben, $"posts/{post}/report", new { reason = "Unkind" });
        await ana.PutAsJsonAsync($"/api/board/posts/{post}", new { title = "x", text = "Nice words" });

        Assert.Equal(1, (await GetAsync(lead, "unread")).GetProperty("toReview").GetInt32());
        Assert.Equal(0, (await GetAsync(ben, "unread")).GetProperty("toReview").GetInt32());
        var report = Assert.Single((await GetAsync(lead, "reports")).EnumerateArray());
        Assert.Equal("Unkind words", Text(report));
        Assert.Single(report.GetProperty("reasons").EnumerateArray());

        await PostAsync(lead, $"posts/{post}/keep");
        Assert.Empty((await GetAsync(lead, "reports")).EnumerateArray());
        Assert.Equal("Nice words", Text((await PostsAsync(ben, topic))[0]));
    }

    [Fact]
    public async Task A_coordinator_removes_and_restores_a_reply()
    {
        var ana = await ClientAsync("Ana");
        var ben = await ClientAsync("Ben");
        var lead = await ClientAsync("Lead", coordinator: true);
        var topic = await StartAsync(ana);
        await PostAsync(ana, $"topics/{topic}/posts", new { text = "Bad" });
        var reply = Id((await PostsAsync(ana, topic))[1]);

        Assert.Equal(HttpStatusCode.OK, await PostAsync(lead, $"posts/{reply}/remove"));
        Assert.Equal("", Text((await PostsAsync(ben, topic))[1]));
        Assert.Equal("", Text((await PostsAsync(ana, topic))[1]));
        Assert.Equal("Bad", Text((await PostsAsync(lead, topic))[1]));
        Assert.Equal(1, await UnreadAsync(ben));
        Assert.Equal(HttpStatusCode.NotFound, (await ana.DeleteAsync($"/api/board/posts/{reply}")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, await PostAsync(lead, $"posts/{reply}/restore"));
        Assert.Equal("Bad", Text((await PostsAsync(ben, topic))[1]));
    }

    [Fact]
    public async Task Removing_the_first_message_hides_the_whole_topic()
    {
        var ana = await ClientAsync("Ana");
        var ben = await ClientAsync("Ben");
        var lead = await ClientAsync("Lead", coordinator: true);
        var topic = await StartAsync(ana);
        await PostAsync(ben, $"topics/{topic}/posts", new { text = "Reply" });
        var posts = await PostsAsync(ana, topic);
        await PostAsync(lead, $"posts/{Id(posts[0])}/remove");

        Assert.Equal(HttpStatusCode.NotFound, (await ana.GetAsync($"/api/board/topics/{topic}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, await PostAsync(ana, $"topics/{topic}/posts", new { text = "x" }));
        Assert.Equal(HttpStatusCode.NotFound, await PostAsync(ana, $"posts/{Id(posts[1])}/report", new { reason = "x" }));
        Assert.Empty((await GetAsync(ana, "topics")).GetProperty("topics").EnumerateArray());
        Assert.Equal(0, await UnreadAsync(ana));
        var seen = Assert.Single((await GetAsync(lead, "topics")).GetProperty("topics").EnumerateArray());
        Assert.True(seen.GetProperty("removed").GetBoolean());
    }

    [Theory]
    [InlineData("", "text")]
    [InlineData("title", " ")]
    [InlineData("title", null)]
    public async Task A_topic_needs_a_title_and_text(string title, string? text)
    {
        Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(await ClientAsync("Ana"), "topics", new { title, text }));
    }

    [Fact]
    public async Task Too_long_messages_are_refused()
    {
        var ana = await ClientAsync("Ana");
        Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(ana, "topics", new { title = "x", text = new string('x', 5001) }));
        Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(ana, "topics", new { title = new string('x', 151), text = "x" }));
    }

    [Fact]
    public async Task Posting_is_limited_per_person()
    {
        using var limited = _factory.WithWebHostBuilder(builder => builder.UseSetting("BoardLimit:Posts", "2"));
        async Task<HttpClient> JoinedAsync(string name)
        {
            await ClientAsync(name);
            var client = limited.CreateClient();
            (await client.PostAsJsonAsync("/api/account/login", new { email = Email(name), password = "correct-horse" }))
                .EnsureSuccessStatusCode();
            return client;
        }
        var ana = await JoinedAsync("Ana");
        var topic = await StartAsync(ana);
        Assert.Equal(HttpStatusCode.OK, await PostAsync(ana, $"topics/{topic}/posts", new { text = "2" }));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostAsync(ana, $"topics/{topic}/posts", new { text = "3" }));
        Assert.Equal(HttpStatusCode.OK, (await ana.GetAsync("/api/board/topics")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, await PostAsync(await JoinedAsync("Ben"), $"topics/{topic}/posts", new { text = "1" }));
    }
}
