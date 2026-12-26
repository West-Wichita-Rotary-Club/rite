using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rite.Api.Accounts;
using Rite.Api.Data;

namespace Rite.Api.Cms;

// Editing the site's content on the site. Editors propose; a coordinator publishes
// (constitution Principles III and IV). A coordinator's own change can be published
// in one step. Public pages read only what is published, from /api/{surface}.
public static class CmsEndpoints
{
    private const long MaxRequestBytes = 256 * 1024;
    private const int HistoryLength = 200;
    private const int MaxCheckedText = 40_000;

    private static readonly JsonSerializerOptions StoredJson = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static void MapCmsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/cms").WithTags("Content editing").RequireAuthorization()
            .WithMetadata(new RequestSizeLimitAttribute(MaxRequestBytes));

        group.MapGet("/", GetAsync).WithName("GetCms")
            .WithSummary("Everything the editing page needs (editors and coordinators)");
        group.MapPost("/changes", ProposeAsync).WithName("ProposeContentChange")
            .WithSummary("Propose adding, editing or deleting an item; a coordinator can publish at once");
        group.MapPost("/changes/{id:guid}/approve", ApproveAsync).WithName("ApproveContentChange")
            .WithSummary("Publish a proposed change (coordinator-only)");
        group.MapPost("/changes/{id:guid}/reject", RejectAsync).WithName("RejectContentChange")
            .WithSummary("Reject a proposed change with a reason (coordinator-only)");
        group.MapPost("/changes/{id:guid}/undo", UndoAsync).WithName("UndoContentChange")
            .WithSummary("Reverse a published change, if the item hasn't changed since (coordinator-only)");
        group.MapDelete("/changes/{id:guid}", WithdrawAsync).WithName("WithdrawContentChange")
            .WithSummary("Withdraw your own proposed change");
        group.MapPost("/checks", CheckAsync).WithName("CheckTranslation")
            .WithSummary("Record that an item's Spanish has been checked");
    }

    private static async Task<IResult> GetAsync(HttpContext http, RiteDbContext db)
    {
        var (account, denied) = await RequireAsync(http, db);
        if (denied is not null)
        {
            return denied;
        }

        var documents = await db.ContentDocuments.AsNoTracking().ToListAsync();
        var content = ContentSchema.Surfaces.ToDictionary(
            s => s.Name, s => Items(JsonNode.Parse(documents.Single(d => d.Surface == s.Name).Json)!, s));
        var changes = await db.ContentChanges.AsNoTracking().ToListAsync();
        var pending = changes.Where(c => c.Status == ReviewStatus.Pending).OrderBy(c => c.CreatedAt);
        var decided = changes.Where(c => c.Status != ReviewStatus.Pending)
            .OrderByDescending(c => c.ReviewedAt).Take(HistoryLength);

        return Results.Ok(new
        {
            surfaces = ContentSchema.Surfaces,
            content,
            pending = pending.Select(c => ToResponse(c, account!, content)),
            history = decided.Select(c => ToResponse(c, account!, content)),
            checks = await db.TranslationChecks.AsNoTracking().ToListAsync()
        });
    }

    private static async Task<IResult> ProposeAsync(ContentChangeRequest request, HttpContext http, RiteDbContext db)
    {
        var (account, denied) = await RequireAsync(http, db);
        if (denied is not null)
        {
            return denied;
        }
        if (request.Publish && !account!.IsCoordinator)
        {
            return Results.Forbid();
        }
        if (ContentSchema.Find(request.Surface) is not { } surface)
        {
            return Results.BadRequest(new ErrorResponse("unknown-surface"));
        }
        if (request.CheckedText?.Length > MaxCheckedText)
        {
            return Results.BadRequest(new ErrorResponse("too-long"));
        }

        var document = await db.ContentDocuments.SingleAsync(d => d.Surface == surface.Name);
        var current = request.ItemId is null
            ? null
            : FindItem(Items(JsonNode.Parse(document.Json)!, surface), request.ItemId);
        // Page text that was never edited has no item yet; its wording is in the web app
        var isNewSiteText = surface.Name == "site-text" && current is null && ContentSchema.IsSiteTextId(request.ItemId);
        if (current is null && !isNewSiteText && (request.ItemId is not null || surface.Name == "site-text"))
        {
            return Results.NotFound();
        }

        var itemId = request.ItemId ?? $"{surface.Name}-{Guid.NewGuid():N}";
        JsonObject? after = null;
        if (!request.Delete)
        {
            var (merged, invalidField) = ContentSchema.Merge(surface.Fields, current, request.Fields ?? []);
            if (merged is null)
            {
                return Results.BadRequest(new { error = "invalid-field", field = invalidField });
            }
            after = merged;
            after["id"] = itemId;
        }
        if (JsonNode.DeepEquals(current, after))
        {
            return Results.BadRequest(new ErrorResponse("no-change"));
        }

        var waiting = await db.ContentChanges.FirstOrDefaultAsync(
            c => c.Surface == surface.Name && c.ItemId == itemId && c.Status == ReviewStatus.Pending);
        if (waiting is not null)
        {
            // Your own waiting change is replaced; someone else's has to be decided first
            if (waiting.AuthorId != account!.Id)
            {
                return Results.Conflict(new ErrorResponse("already-waiting"));
            }
            db.ContentChanges.Remove(waiting);
        }

        var change = new ContentChange
        {
            Id = Guid.NewGuid(),
            Surface = surface.Name,
            ItemId = itemId,
            BeforeJson = current?.ToJsonString(StoredJson),
            AfterJson = after?.ToJsonString(StoredJson),
            CheckedText = after is null ? null : request.CheckedText,
            Status = ReviewStatus.Pending,
            AuthorId = account!.Id,
            AuthorName = DisplayName(account),
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.ContentChanges.Add(change);
        return request.Publish ? await PublishAsync(change, account, db) : await SaveAsync(db);
    }

    private static async Task<IResult> ApproveAsync(Guid id, HttpContext http, RiteDbContext db)
    {
        var (account, denied) = await RequireAsync(http, db, coordinator: true);
        if (denied is not null)
        {
            return denied;
        }
        var change = await db.ContentChanges.FindAsync(id);
        return change is not { Status: ReviewStatus.Pending } ? Results.NotFound() : await PublishAsync(change, account!, db);
    }

    private static async Task<IResult> RejectAsync(
        Guid id, ReviewDecisionRequest request, HttpContext http, RiteDbContext db)
    {
        var (account, denied) = await RequireAsync(http, db, coordinator: true);
        if (denied is not null)
        {
            return denied;
        }
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return Results.BadRequest(new ErrorResponse("reason-required"));
        }
        var change = await db.ContentChanges.FindAsync(id);
        if (change is not { Status: ReviewStatus.Pending })
        {
            return Results.NotFound();
        }
        change.Status = ReviewStatus.Rejected;
        change.RejectionReason = request.Reason.Trim();
        MarkReviewed(change, account!);
        return await SaveAsync(db);
    }

    private static async Task<IResult> UndoAsync(Guid id, HttpContext http, RiteDbContext db)
    {
        var (account, denied) = await RequireAsync(http, db, coordinator: true);
        if (denied is not null)
        {
            return denied;
        }
        var original = await db.ContentChanges.FindAsync(id);
        if (original is not { Status: ReviewStatus.Approved })
        {
            return Results.NotFound();
        }
        var reverse = new ContentChange
        {
            Id = Guid.NewGuid(),
            Surface = original.Surface,
            ItemId = original.ItemId,
            BeforeJson = original.AfterJson,
            AfterJson = original.BeforeJson,
            AuthorId = account!.Id,
            AuthorName = DisplayName(account),
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.ContentChanges.Add(reverse);
        return await PublishAsync(reverse, account, db);
    }

    private static async Task<IResult> WithdrawAsync(Guid id, HttpContext http, RiteDbContext db)
    {
        var (account, denied) = await RequireAsync(http, db);
        if (denied is not null)
        {
            return denied;
        }
        var change = await db.ContentChanges.FindAsync(id);
        if (change is not { Status: ReviewStatus.Pending } || change.AuthorId != account!.Id)
        {
            return Results.NotFound();
        }
        db.ContentChanges.Remove(change);
        return await SaveAsync(db);
    }

    private static async Task<IResult> CheckAsync(TranslationCheckRequest request, HttpContext http, RiteDbContext db)
    {
        var (account, denied) = await RequireAsync(http, db);
        if (denied is not null)
        {
            return denied;
        }
        if (ContentSchema.Find(request.Surface) is null || request.ItemId is not { Length: > 0 and <= 200 } ||
            request.Text is not { Length: > 0 and <= MaxCheckedText })
        {
            return Results.BadRequest(new ErrorResponse("invalid-check"));
        }
        await RecordCheckAsync(db, request.Surface!, request.ItemId, request.Text, DisplayName(account!));
        return await SaveAsync(db);
    }

    private static async Task<IResult> PublishAsync(ContentChange change, Account reviewer, RiteDbContext db)
    {
        var surface = ContentSchema.Find(change.Surface)!;
        var document = await db.ContentDocuments.SingleAsync(d => d.Surface == change.Surface);
        var root = JsonNode.Parse(document.Json)!;
        var items = Items(root, surface);
        var current = FindItem(items, change.ItemId);
        if (!JsonNode.DeepEquals(current, Parse(change.BeforeJson)))
        {
            return Results.Conflict(new ErrorResponse("changed-since"));
        }

        var after = Parse(change.AfterJson);
        if (current is null)
        {
            items.Add(after);
        }
        else if (after is null)
        {
            items.Remove(current);
        }
        else
        {
            items[items.IndexOf(current)] = after;
        }

        document.Json = root.ToJsonString(StoredJson);
        document.UpdatedAt = DateTimeOffset.UtcNow;
        change.Status = ReviewStatus.Approved;
        MarkReviewed(change, reviewer);
        if (change.CheckedText is not null)
        {
            await RecordCheckAsync(db, change.Surface, change.ItemId, change.CheckedText, change.AuthorName);
        }
        return await SaveAsync(db);
    }

    private static async Task<IResult> SaveAsync(RiteDbContext db)
    {
        try
        {
            await db.SaveChangesAsync();
            return Results.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict(new ErrorResponse("changed-since"));
        }
    }

    private static async Task RecordCheckAsync(RiteDbContext db, string surface, string itemId, string text, string name)
    {
        var check = await db.TranslationChecks.FindAsync(surface, itemId);
        if (check is null)
        {
            check = new TranslationCheck { Surface = surface, ItemId = itemId, Text = text, CheckedBy = name };
            db.TranslationChecks.Add(check);
        }
        check.Text = text;
        check.CheckedBy = name;
        check.CheckedAt = DateTimeOffset.UtcNow;
    }

    private static void MarkReviewed(ContentChange change, Account reviewer)
    {
        change.ReviewerName = DisplayName(reviewer);
        change.ReviewedAt = DateTimeOffset.UtcNow;
    }

    private static async Task<(Account? Account, IResult? Denied)> RequireAsync(
        HttpContext http, RiteDbContext db, bool coordinator = false)
    {
        var account = await AccountEndpoints.CurrentAccountAsync(http, db);
        if (account is null)
        {
            return (null, Results.Unauthorized());
        }
        var allowed = account.IsCoordinator || (account.IsEditor && !coordinator);
        return (account, allowed ? null : Results.Forbid());
    }

    private static string DisplayName(Account account) =>
        string.IsNullOrWhiteSpace(account.Name) ? account.Email : account.Name;

    private static JsonArray Items(JsonNode root, ContentSurface surface) => root[surface.List]!.AsArray();

    private static JsonObject? FindItem(JsonArray items, string id) =>
        items.OfType<JsonObject>().FirstOrDefault(i => i["id"]?.GetValue<string>() == id);

    private static JsonNode? Parse(string? json) => json is null ? null : JsonNode.Parse(json);

    private static object ToResponse(ContentChange change, Account viewer, Dictionary<string, JsonArray> content)
    {
        var after = Parse(change.AfterJson);
        return new
        {
            change.Id,
            change.Surface,
            change.ItemId,
            before = Parse(change.BeforeJson),
            after,
            spanishChecked = change.CheckedText is not null,
            status = change.Status.ToString().ToLowerInvariant(),
            change.AuthorName,
            isMine = change.AuthorId == viewer.Id,
            change.CreatedAt,
            change.ReviewerName,
            change.ReviewedAt,
            change.RejectionReason,
            canUndo = change.Status == ReviewStatus.Approved &&
                JsonNode.DeepEquals(FindItem(content[change.Surface], change.ItemId), after)
        };
    }
}

public record ContentChangeRequest(
    string? Surface, string? ItemId, JsonObject? Fields, string? CheckedText, bool Delete = false, bool Publish = false);

public record TranslationCheckRequest(string? Surface, string? ItemId, string? Text);
