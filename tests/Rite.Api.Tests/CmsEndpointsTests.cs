using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rite.Api.Cms;
using Rite.Api.Data;
using Xunit;

namespace Rite.Api.Tests;

public sealed class CmsEndpointsTests : IDisposable
{
    // A fresh site per test: these tests change published content
    private readonly RiteApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private async Task<HttpClient> ClientAsync(bool editor = false, bool coordinator = false)
    {
        var email = $"cms-{Guid.NewGuid():N}@example.com";
        var client = _factory.CreateClient();
        (await client.PostAsJsonAsync("/api/account/register", new { email, password = "correct-horse", name = "Pat" }))
            .EnsureSuccessStatusCode();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RiteDbContext>();
        var account = await db.Accounts.SingleAsync(a => a.Email == email);
        account.IsEditor = editor;
        account.IsCoordinator = coordinator;
        await db.SaveChangesAsync();
        return client;
    }

    private static object Edit(string english, string? spanish = "¿Qué es RITE?", bool publish = false) => new
    {
        surface = "faq",
        itemId = "faq-1",
        fields = new { question = new { en = english, es = spanish } },
        publish
    };

    private async Task<JsonElement> PublicFaqAsync(string id = "faq-1") =>
        (await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/faq")).GetProperty("faqs").EnumerateArray()
        .FirstOrDefault(f => f.GetProperty("id").GetString() == id);

    private async Task<string?> PublicQuestionAsync() =>
        (await PublicFaqAsync()).GetProperty("question").GetProperty("en").GetString();

    private static async Task<JsonElement> StateAsync(HttpClient client) => await client.GetFromJsonAsync<JsonElement>("/api/cms");

    private static async Task<string> PendingIdAsync(HttpClient client) =>
        (await StateAsync(client)).GetProperty("pending")[0].GetProperty("id").GetString()!;

    private static async Task AssertErrorAsync(HttpStatusCode status, string error, HttpResponseMessage response)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(error, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
    }

    [Fact]
    public async Task Only_editors_and_coordinators_get_in()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/cms")).StatusCode);
        var member = await ClientAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync("/api/cms")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.PostAsJsonAsync("/api/cms/changes", Edit("X"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await ClientAsync(editor: true)).GetAsync("/api/cms")).StatusCode);
    }

    [Fact]
    public async Task A_coordinator_grants_and_removes_the_editor_role()
    {
        var coordinator = await ClientAsync(coordinator: true);
        var member = await ClientAsync();
        var email = (await member.GetFromJsonAsync<JsonElement>("/api/account/me")).GetProperty("email").GetString();
        var id = (await coordinator.GetFromJsonAsync<JsonElement>("/api/account/users")).EnumerateArray()
            .Single(u => u.GetProperty("email").GetString() == email).GetProperty("id").GetString();

        Assert.Equal(HttpStatusCode.Forbidden, (await member.PostAsync($"/api/account/users/{id}/make-editor", null)).StatusCode);
        (await coordinator.PostAsync($"/api/account/users/{id}/make-editor", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await member.GetAsync("/api/cms")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync("/api/account/users")).StatusCode);
        (await coordinator.PostAsync($"/api/account/users/{id}/remove-editor", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync("/api/cms")).StatusCode);
    }

    [Fact]
    public async Task An_editors_change_is_public_only_after_a_coordinator_publishes_it()
    {
        var editor = await ClientAsync(editor: true);
        var coordinator = await ClientAsync(coordinator: true);
        var original = await PublicQuestionAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await editor.PostAsJsonAsync("/api/cms/changes", Edit("New?", publish: true))).StatusCode);
        (await editor.PostAsJsonAsync("/api/cms/changes", Edit("New?"))).EnsureSuccessStatusCode();
        Assert.Equal(original, await PublicQuestionAsync());

        var id = await PendingIdAsync(editor);
        Assert.Equal(HttpStatusCode.Forbidden, (await editor.PostAsync($"/api/cms/changes/{id}/approve", null)).StatusCode);
        (await coordinator.PostAsync($"/api/cms/changes/{id}/approve", null)).EnsureSuccessStatusCode();

        var published = await PublicFaqAsync();
        Assert.Equal("New?", published.GetProperty("question").GetProperty("en").GetString());
        Assert.Equal("¿Qué es RITE?", published.GetProperty("question").GetProperty("es").GetString());
        // Fields that can't be edited are still there
        Assert.True(published.TryGetProperty("claimStatus", out _));
        Assert.True(published.TryGetProperty("answer", out _));
        Assert.Equal(HttpStatusCode.NotFound, (await coordinator.PostAsync($"/api/cms/changes/{id}/approve", null)).StatusCode);
    }

    [Fact]
    public async Task Rejecting_needs_a_reason_and_changes_nothing()
    {
        var editor = await ClientAsync(editor: true);
        var coordinator = await ClientAsync(coordinator: true);
        var original = await PublicQuestionAsync();
        (await editor.PostAsJsonAsync("/api/cms/changes", Edit("New?"))).EnsureSuccessStatusCode();
        var id = await PendingIdAsync(editor);

        await AssertErrorAsync(HttpStatusCode.BadRequest, "reason-required",
            await coordinator.PostAsJsonAsync($"/api/cms/changes/{id}/reject", new { reason = " " }));
        (await coordinator.PostAsJsonAsync($"/api/cms/changes/{id}/reject", new { reason = "Not accurate" })).EnsureSuccessStatusCode();

        Assert.Equal(original, await PublicQuestionAsync());
        var history = (await StateAsync(editor)).GetProperty("history")[0];
        Assert.Equal("rejected", history.GetProperty("status").GetString());
        Assert.Equal("Not accurate", history.GetProperty("rejectionReason").GetString());
    }

    [Fact]
    public async Task A_coordinator_can_publish_at_once_and_undo()
    {
        var coordinator = await ClientAsync(coordinator: true);
        var original = (await PublicFaqAsync()).GetRawText();
        (await coordinator.PostAsJsonAsync("/api/cms/changes", Edit("First", publish: true))).EnsureSuccessStatusCode();
        (await coordinator.PostAsJsonAsync("/api/cms/changes", Edit("Second", publish: true))).EnsureSuccessStatusCode();

        var history = (await StateAsync(coordinator)).GetProperty("history").EnumerateArray().ToList();
        Assert.True(history[0].GetProperty("canUndo").GetBoolean());
        Assert.False(history[1].GetProperty("canUndo").GetBoolean());
        await AssertErrorAsync(HttpStatusCode.Conflict, "changed-since",
            await coordinator.PostAsync($"/api/cms/changes/{history[1].GetProperty("id").GetString()}/undo", null));

        (await coordinator.PostAsync($"/api/cms/changes/{history[0].GetProperty("id").GetString()}/undo", null)).EnsureSuccessStatusCode();
        Assert.Equal("First", await PublicQuestionAsync());
        (await coordinator.PostAsync($"/api/cms/changes/{history[1].GetProperty("id").GetString()}/undo", null)).EnsureSuccessStatusCode();
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(original), JsonNode.Parse((await PublicFaqAsync()).GetRawText())));
    }

    [Fact]
    public async Task A_change_made_against_older_content_is_not_published_over_newer_content()
    {
        var editor = await ClientAsync(editor: true);
        var coordinator = await ClientAsync(coordinator: true);
        (await editor.PostAsJsonAsync("/api/cms/changes", Edit("From the editor"))).EnsureSuccessStatusCode();
        await AssertErrorAsync(HttpStatusCode.Conflict, "already-waiting",
            await coordinator.PostAsJsonAsync("/api/cms/changes", Edit("From the coordinator", publish: true)));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RiteDbContext>();
            var document = (await db.ContentDocuments.FindAsync("faq"))!;
            var root = JsonNode.Parse(document.Json)!;
            root["faqs"]![0]!["question"]!["en"] = "Newer";
            document.Json = root.ToJsonString();
            await db.SaveChangesAsync();
        }

        await AssertErrorAsync(HttpStatusCode.Conflict, "changed-since",
            await coordinator.PostAsync($"/api/cms/changes/{await PendingIdAsync(editor)}/approve", null));
        Assert.Equal("Newer", await PublicQuestionAsync());
    }

    [Fact]
    public async Task Editing_again_replaces_your_waiting_change_and_you_can_withdraw_it()
    {
        var editor = await ClientAsync(editor: true);
        var other = await ClientAsync(editor: true);
        (await editor.PostAsJsonAsync("/api/cms/changes", Edit("One"))).EnsureSuccessStatusCode();
        (await editor.PostAsJsonAsync("/api/cms/changes", Edit("Two"))).EnsureSuccessStatusCode();
        Assert.Equal(1, (await StateAsync(editor)).GetProperty("pending").GetArrayLength());

        var id = await PendingIdAsync(editor);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/cms/changes/{id}")).StatusCode);
        (await editor.DeleteAsync($"/api/cms/changes/{id}")).EnsureSuccessStatusCode();
        Assert.Equal(0, (await StateAsync(editor)).GetProperty("pending").GetArrayLength());
    }

    [Fact]
    public async Task Items_can_be_added_deleted_and_brought_back()
    {
        var coordinator = await ClientAsync(coordinator: true);
        (await coordinator.PostAsJsonAsync("/api/cms/changes", new
        {
            surface = "faq",
            fields = new { question = new { en = "Added?" }, answer = new { en = "Yes", es = "Sí" }, category = "host" },
            publish = true
        })).EnsureSuccessStatusCode();
        var id = (await StateAsync(coordinator)).GetProperty("history")[0].GetProperty("itemId").GetString()!;
        Assert.Equal("Added?", (await PublicFaqAsync(id)).GetProperty("question").GetProperty("en").GetString());

        (await coordinator.PostAsJsonAsync("/api/cms/changes", new { surface = "faq", itemId = id, delete = true, publish = true }))
            .EnsureSuccessStatusCode();
        Assert.Equal(JsonValueKind.Undefined, (await PublicFaqAsync(id)).ValueKind);

        var deletion = (await StateAsync(coordinator)).GetProperty("history")[0].GetProperty("id").GetString();
        (await coordinator.PostAsync($"/api/cms/changes/{deletion}/undo", null)).EnsureSuccessStatusCode();
        Assert.Equal("Sí", (await PublicFaqAsync(id)).GetProperty("answer").GetProperty("es").GetString());
    }

    [Theory]
    [InlineData("faq", "faq-1", """{"claimStatus":"verified"}""", "claimStatus")]
    [InlineData("faq", "faq-1", """{"question":{"en":" ","es":"x"}}""", "question")]
    [InlineData("faq", "faq-1", """{"question":{"en":"x","fr":"x"}}""", "question")]
    [InlineData("faq", "faq-1", """{"question":"x"}""", "question")]
    [InlineData("faq", "faq-1", """{"category":"other"}""", "category")]
    [InlineData("faq", null, """{"question":{"en":"x"}}""", "answer")]
    [InlineData("alumni", "armida-hight", """{"participation":[{"role":"leader","years":["x"]}]}""", "participation")]
    [InlineData("alumni", "armida-hight", """{"participation":[{"role":"admin","years":[1996]}]}""", "participation")]
    [InlineData("alumni", "armida-hight", """{"suggestions":[]}""", "suggestions")]
    public async Task Unacceptable_fields_are_refused(string surface, string? itemId, string fields, string field)
    {
        var editor = await ClientAsync(editor: true);
        var response = await editor.PostAsJsonAsync(
            "/api/cms/changes", new { surface, itemId, fields = JsonNode.Parse(fields) });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(field, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("field").GetString());
    }

    [Fact]
    public async Task Page_text_can_be_changed_and_undone()
    {
        var coordinator = await ClientAsync(coordinator: true);
        object Text(string id) => new
        {
            surface = "site-text", itemId = id, fields = new { text = new { en = "Welcome", es = "Bienvenidos" } }, publish = true
        };
        Assert.Equal(HttpStatusCode.NotFound, (await coordinator.PostAsJsonAsync("/api/cms/changes", Text("bad id!"))).StatusCode);
        (await coordinator.PostAsJsonAsync("/api/cms/changes", Text("sections.loginTitle"))).EnsureSuccessStatusCode();

        async Task<JsonElement> PublicAsync() =>
            (await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/site-text")).GetProperty("items");
        Assert.Equal("Bienvenidos", (await PublicAsync())[0].GetProperty("text").GetProperty("es").GetString());

        var id = (await StateAsync(coordinator)).GetProperty("history")[0].GetProperty("id").GetString();
        (await coordinator.PostAsync($"/api/cms/changes/{id}/undo", null)).EnsureSuccessStatusCode();
        Assert.Equal(0, (await PublicAsync()).GetArrayLength());
    }

    [Fact]
    public async Task Spanish_checks_are_recorded_directly_and_when_a_checked_change_is_published()
    {
        var editor = await ClientAsync(editor: true);
        var coordinator = await ClientAsync(coordinator: true);
        (await editor.PostAsJsonAsync("/api/cms/checks", new { surface = "faq", itemId = "faq-2", text = "wording" })).EnsureSuccessStatusCode();
        (await editor.PostAsJsonAsync("/api/cms/changes", new
        {
            surface = "faq", itemId = "faq-1", fields = new { question = new { en = "Q", es = "P" } }, checkedText = "new wording"
        })).EnsureSuccessStatusCode();
        Assert.Equal(1, (await StateAsync(editor)).GetProperty("checks").GetArrayLength());

        (await coordinator.PostAsync($"/api/cms/changes/{await PendingIdAsync(editor)}/approve", null)).EnsureSuccessStatusCode();
        var checks = (await StateAsync(editor)).GetProperty("checks").EnumerateArray();
        Assert.Equal("new wording", checks.Single(c => c.GetProperty("itemId").GetString() == "faq-1").GetProperty("text").GetString());
    }

    // An unchanged item sent back through the form has to survive exactly
    [Fact]
    public async Task Every_existing_item_passes_its_own_schema_unchanged()
    {
        var state = await StateAsync(await ClientAsync(editor: true));
        foreach (var surface in ContentSchema.Surfaces)
        {
            foreach (var element in state.GetProperty("content").GetProperty(surface.Name).EnumerateArray())
            {
                var item = JsonNode.Parse(element.GetRawText())!.AsObject();
                var (merged, invalid) = ContentSchema.Merge(surface.Fields, item, Submitted(surface.Fields, item));
                Assert.True(invalid is null, $"{surface.Name} {item["id"]}: {invalid}");
                Assert.True(JsonNode.DeepEquals(item, merged), $"{surface.Name} {item["id"]} changed");
            }
        }
    }

    private static JsonObject Submitted(ContentField[] fields, JsonObject item)
    {
        var result = new JsonObject();
        foreach (var field in fields.Where(f => item.ContainsKey(f.Name)))
        {
            result[field.Name] = field.Type == "list"
                ? new JsonArray(item[field.Name]!.AsArray().Select(e => (JsonNode?)Submitted(field.Fields!, e!.AsObject())).ToArray())
                : item[field.Name]!.DeepClone();
        }
        return result;
    }
}
