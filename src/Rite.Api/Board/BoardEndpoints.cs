using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Rite.Api.Accounts;
using Rite.Api.Data;

namespace Rite.Api.Board;

// A message board for members a coordinator let in. Nothing here is ever public, so
// messages aren't reviewed before they appear (constitution Principle III is about
// public release); members report messages and coordinators remove them instead.
// Members see each other's names, never their email addresses.
public static class BoardEndpoints
{
    private const string PostingLimit = "board-posting";
    private const string AccountKey = "board-account";
    private const long MaxRequestBytes = 64 * 1024;
    private const int MaxTitle = 150;
    private const int MaxText = 5000;
    private const int MaxReason = 500;
    private const int TopicsPerPage = 30;
    private const int PostsPerPage = 50;

    public static void AddBoardLimit(this IServiceCollection services, IConfiguration configuration) =>
        services.Configure<RateLimiterOptions>(options => options.AddPolicy(PostingLimit, http =>
            RateLimitPartition.GetFixedWindowLimiter(
                http.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = configuration.GetValue("BoardLimit:Posts", 20),
                    Window = TimeSpan.FromMinutes(10)
                })));

    public static void MapBoardEndpoints(this IEndpointRouteBuilder app)
    {
        var signedIn = app.MapGroup("/api/board").WithTags("Message board").RequireAuthorization()
            .WithMetadata(new RequestSizeLimitAttribute(MaxRequestBytes));
        signedIn.MapPost("/join", JoinAsync).WithName("AskToJoinBoard")
            .WithSummary("Ask a coordinator to be let into the message board");

        var members = signedIn.MapGroup("").AddEndpointFilter(RequireMemberAsync);
        members.MapGet("/unread", GetUnreadAsync).WithName("GetBoardUnread")
            .WithSummary("How many messages are unread, and how much waits for a coordinator");
        members.MapPost("/read-all", ReadAllAsync).WithName("MarkBoardRead").WithSummary("Mark every message as read");
        members.MapGet("/topics", ListTopicsAsync).WithName("ListBoardTopics")
            .WithSummary("Topics, latest activity first; `before` continues after a page's `next`");
        members.MapPost("/topics", CreateTopicAsync).WithName("CreateBoardTopic").WithSummary("Start a topic")
            .RequireRateLimiting(PostingLimit);
        members.MapGet("/topics/{id:long}", GetTopicAsync).WithName("GetBoardTopic")
            .WithSummary("A topic's latest messages, oldest first; `before` gives earlier ones");
        members.MapPost("/topics/{id:long}/posts", ReplyAsync).WithName("ReplyToBoardTopic")
            .WithSummary("Reply to a topic").RequireRateLimiting(PostingLimit);
        members.MapPost("/topics/{id:long}/read", MarkReadAsync).WithName("MarkBoardTopicRead")
            .WithSummary("Record the last message read in a topic");
        members.MapPut("/posts/{id:long}", EditPostAsync).WithName("EditBoardPost").WithSummary("Edit your own message");
        members.MapDelete("/posts/{id:long}", DeletePostAsync).WithName("DeleteBoardPost")
            .WithSummary("Delete your own message");
        members.MapPost("/posts/{id:long}/report", ReportAsync).WithName("ReportBoardPost")
            .WithSummary("Report a message to the coordinators").RequireRateLimiting(PostingLimit);

        var coordinators = members.MapGroup("").AddEndpointFilter(async (context, next) =>
            Current(context.HttpContext).IsCoordinator ? await next(context) : Results.Forbid());
        coordinators.MapGet("/reports", ListReportsAsync).WithName("ListBoardReports")
            .WithSummary("Reported messages that nobody decided on yet (coordinator-only)");
        coordinators.MapPost("/posts/{id:long}/keep", KeepAsync).WithName("KeepBoardPost")
            .WithSummary("Settle a message's reports without removing it (coordinator-only)");
        coordinators.MapPost("/posts/{id:long}/remove", (long id, HttpContext http, RiteDbContext db) =>
                SetRemovedAsync(id, true, http, db))
            .WithName("RemoveBoardPost").WithSummary("Hide a message, or a whole topic by its first message (coordinator-only)");
        coordinators.MapPost("/posts/{id:long}/restore", (long id, HttpContext http, RiteDbContext db) =>
                SetRemovedAsync(id, false, http, db))
            .WithName("RestoreBoardPost").WithSummary("Show a removed message again (coordinator-only)");
    }

    // Also used when someone is let in, so a new member doesn't start with years of unread messages
    internal static Task MarkAllReadAsync(RiteDbContext db, Guid accountId) =>
        db.Database.ExecuteSqlAsync($"""
            INSERT INTO "BoardReads" ("AccountId", "TopicId", "LastReadPostId")
            SELECT {accountId}, "TopicId", MAX("Id") FROM "BoardPosts" WHERE true GROUP BY "TopicId"
            ON CONFLICT ("AccountId", "TopicId") DO UPDATE SET "LastReadPostId" = excluded."LastReadPostId"
            """);

    private static async ValueTask<object?> RequireMemberAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var account = await AccountEndpoints.CurrentAccountAsync(http, http.RequestServices.GetRequiredService<RiteDbContext>());
        if (account is null)
        {
            return Results.Unauthorized();
        }
        if (!account.IsCoordinator && account.BoardAccess != BoardAccess.Member)
        {
            return Results.Forbid();
        }
        http.Items[AccountKey] = account;
        http.Response.Headers.CacheControl = "no-store";
        return await next(context);
    }

    private static Account Current(HttpContext http) => (Account)http.Items[AccountKey]!;

    private static async Task<IResult> JoinAsync(HttpContext http, RiteDbContext db)
    {
        var account = await AccountEndpoints.CurrentAccountAsync(http, db);
        if (account is null)
        {
            return Results.Unauthorized();
        }
        if (string.IsNullOrWhiteSpace(account.Name))
        {
            return Results.BadRequest(new ErrorResponse("name-required"));
        }
        if (account.BoardAccess == BoardAccess.None)
        {
            account.BoardAccess = BoardAccess.Requested;
            await db.SaveChangesAsync();
        }
        return Results.Ok();
    }

    private static async Task<IResult> GetUnreadAsync(HttpContext http, RiteDbContext db)
    {
        var account = Current(http);
        var unread = await Unread(db, account.Id)
            .CountAsync(p => !db.BoardPosts.Any(
                o => o.TopicId == p.TopicId && o.IsOpening && o.State == BoardPostState.Removed));
        var toReview = !account.IsCoordinator
            ? 0
            : await db.BoardReports.Where(r => r.ResolvedById == null).Select(r => r.PostId).Distinct().CountAsync();
        var toLetIn = !account.IsCoordinator
            ? 0
            : await db.Accounts.CountAsync(a => a.BoardAccess == BoardAccess.Requested && a.IsActive && !a.IsCoordinator);
        var newFeedback = !account.IsCoordinator ? 0 : await db.Feedback.CountAsync(f => f.Status == FeedbackStatus.New);
        return Results.Ok(new { unread, toReview, toLetIn, newFeedback });
    }

    private static async Task<IResult> ReadAllAsync(HttpContext http, RiteDbContext db)
    {
        await MarkAllReadAsync(db, Current(http).Id);
        return Results.Ok();
    }

    private static async Task<IResult> ListTopicsAsync(long? before, HttpContext http, RiteDbContext db)
    {
        var account = Current(http);
        var unread = Unread(db, account.Id);
        var rows = await db.BoardTopics
            .Select(t => new
            {
                t.Id,
                t.Title,
                Opening = db.BoardPosts.First(p => p.TopicId == t.Id && p.IsOpening),
                Last = db.BoardPosts.Where(p => p.TopicId == t.Id).OrderByDescending(p => p.Id).First(),
                Replies = db.BoardPosts.Count(p => p.TopicId == t.Id && !p.IsOpening && p.State == BoardPostState.Visible),
                Unread = unread.Count(p => p.TopicId == t.Id)
            })
            .Where(r => account.IsCoordinator || r.Opening.State != BoardPostState.Removed)
            .Where(r => before == null || r.Last.Id < before)
            .OrderByDescending(r => r.Last.Id)
            .Take(TopicsPerPage + 1)
            .AsNoTracking()
            .ToListAsync();

        var page = rows.Take(TopicsPerPage).ToList();
        var people = await PeopleAsync(db, page.SelectMany(r => new[] { r.Opening.AuthorId, r.Last.AuthorId }));
        return Results.Ok(new
        {
            topics = page.Select(r => new
            {
                r.Id,
                r.Title,
                author = people.GetValueOrDefault(r.Opening.AuthorId),
                r.Replies,
                unread = r.Opening.State == BoardPostState.Removed ? 0 : r.Unread,
                lastAuthor = people.GetValueOrDefault(r.Last.AuthorId),
                lastPostAt = r.Last.CreatedAt,
                removed = r.Opening.State == BoardPostState.Removed
            }),
            next = rows.Count > TopicsPerPage ? page[^1].Last.Id : (long?)null
        });
    }

    private static async Task<IResult> CreateTopicAsync(BoardPostRequest request, HttpContext http, RiteDbContext db)
    {
        var account = Current(http);
        if (Invalid(request, account, needsTitle: true) is { } invalid)
        {
            return invalid;
        }
        await using var transaction = await db.Database.BeginTransactionAsync();
        var topic = new BoardTopic { Title = request.Title!.Trim() };
        db.BoardTopics.Add(topic);
        await db.SaveChangesAsync();
        await AddPostAsync(db, topic.Id, account, request.Text!, isOpening: true);
        await transaction.CommitAsync();
        return Results.Ok(new { topic.Id });
    }

    private static async Task<IResult> GetTopicAsync(long id, long? before, HttpContext http, RiteDbContext db)
    {
        var account = Current(http);
        if (await FindTopicAsync(db, id, account) is not { } found)
        {
            return Results.NotFound();
        }
        var posts = await db.BoardPosts.AsNoTracking()
            .Where(p => p.TopicId == id && (before == null || p.Id < before))
            .OrderByDescending(p => p.Id)
            .Take(PostsPerPage + 1)
            .ToListAsync();
        var hasEarlier = posts.Count > PostsPerPage;
        var page = posts.Take(PostsPerPage).Reverse().ToList();
        var people = await PeopleAsync(db, page.Select(p => p.AuthorId));
        return Results.Ok(new
        {
            found.Topic.Id,
            found.Topic.Title,
            removed = found.Opening.State == BoardPostState.Removed,
            readUpTo = await db.BoardReads.Where(r => r.AccountId == account.Id && r.TopicId == id)
                .Select(r => r.LastReadPostId).FirstOrDefaultAsync(),
            hasEarlier,
            posts = page.Select(p => new
            {
                p.Id,
                p.IsOpening,
                author = people.GetValueOrDefault(p.AuthorId),
                isMine = p.AuthorId == account.Id,
                state = p.State.ToString().ToLowerInvariant(),
                text = p.State == BoardPostState.Visible || account.IsCoordinator ? p.Text : "",
                p.CreatedAt,
                p.EditedAt
            })
        });
    }

    private static async Task<IResult> ReplyAsync(long id, BoardPostRequest request, HttpContext http, RiteDbContext db)
    {
        var account = Current(http);
        if (await FindTopicAsync(db, id, account) is not { } found || found.Opening.State == BoardPostState.Removed)
        {
            return Results.NotFound();
        }
        if (Invalid(request, account, needsTitle: false) is { } invalid)
        {
            return invalid;
        }
        await AddPostAsync(db, id, account, request.Text!, isOpening: false);
        return Results.Ok();
    }

    private static async Task<IResult> MarkReadAsync(long id, BoardReadRequest request, HttpContext http, RiteDbContext db)
    {
        // Only a message that exists: a made-up high number would hide every later one
        if (await FindTopicAsync(db, id, Current(http)) is null ||
            !await db.BoardPosts.AnyAsync(p => p.Id == request.PostId && p.TopicId == id))
        {
            return Results.NotFound();
        }
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "BoardReads" ("AccountId", "TopicId", "LastReadPostId")
            VALUES ({Current(http).Id}, {id}, {request.PostId})
            ON CONFLICT ("AccountId", "TopicId")
            DO UPDATE SET "LastReadPostId" = MAX("LastReadPostId", excluded."LastReadPostId")
            """);
        return Results.Ok();
    }

    private static async Task<IResult> EditPostAsync(long id, BoardPostRequest request, HttpContext http, RiteDbContext db)
    {
        var account = Current(http);
        if (await FindPostAsync(db, id, account) is not { State: BoardPostState.Visible } post || post.AuthorId != account.Id)
        {
            return Results.NotFound();
        }
        if (Invalid(request, account, needsTitle: post.IsOpening) is { } invalid)
        {
            return invalid;
        }
        if (post.IsOpening)
        {
            (await db.BoardTopics.SingleAsync(t => t.Id == post.TopicId)).Title = request.Title!.Trim();
        }
        post.Text = request.Text!.Trim();
        post.EditedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return Results.Ok();
    }

    private static async Task<IResult> DeletePostAsync(long id, HttpContext http, RiteDbContext db)
    {
        var account = Current(http);
        if (await FindPostAsync(db, id, account) is not { State: BoardPostState.Visible } post || post.AuthorId != account.Id)
        {
            return Results.NotFound();
        }
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (post.IsOpening && !await db.BoardPosts.AnyAsync(p => p.TopicId == post.TopicId && p.Id != id))
        {
            db.BoardPosts.Remove(post);
            await db.SaveChangesAsync();
            await db.BoardReads.Where(r => r.TopicId == post.TopicId).ExecuteDeleteAsync();
            await db.BoardTopics.Where(t => t.Id == post.TopicId).ExecuteDeleteAsync();
        }
        else
        {
            // Other people's replies stay, so the message leaves a gap instead of vanishing
            post.Text = "";
            post.State = BoardPostState.Deleted;
            await db.SaveChangesAsync();
        }
        await transaction.CommitAsync();
        return Results.Ok();
    }

    private static async Task<IResult> ReportAsync(long id, ReviewDecisionRequest request, HttpContext http, RiteDbContext db)
    {
        var account = Current(http);
        if (await FindPostAsync(db, id, account) is not { State: BoardPostState.Visible } post)
        {
            return Results.NotFound();
        }
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length > MaxReason)
        {
            return Results.BadRequest(new ErrorResponse("reason-required"));
        }
        if (!await db.BoardReports.AnyAsync(r => r.PostId == id && r.ReporterId == account.Id && r.ResolvedById == null))
        {
            db.BoardReports.Add(new BoardReport
            {
                PostId = id,
                TopicId = post.TopicId,
                PostAuthorId = post.AuthorId,
                Title = (await db.BoardTopics.SingleAsync(t => t.Id == post.TopicId)).Title,
                Text = post.Text,
                ReporterId = account.Id,
                Reason = request.Reason.Trim(),
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        }
        return Results.Ok();
    }

    private static async Task<IResult> ListReportsAsync(RiteDbContext db)
    {
        var reports = await db.BoardReports.AsNoTracking().Where(r => r.ResolvedById == null).OrderBy(r => r.Id).ToListAsync();
        var people = await PeopleAsync(db, reports.SelectMany(r => new[] { r.PostAuthorId, r.ReporterId }));
        var postIds = reports.Select(r => r.PostId).ToList();
        var existing = await db.BoardPosts.Where(p => postIds.Contains(p.Id) && p.State == BoardPostState.Visible)
            .Select(p => p.Id).ToListAsync();
        return Results.Ok(reports.GroupBy(r => r.PostId).Select(group => new
        {
            postId = group.Key,
            group.First().TopicId,
            group.First().Title,
            group.First().Text,
            author = people.GetValueOrDefault(group.First().PostAuthorId),
            canRemove = existing.Contains(group.Key),
            reasons = group.Select(r => new { by = people.GetValueOrDefault(r.ReporterId)?.Name, r.Reason, r.CreatedAt })
        }));
    }

    private static async Task<IResult> KeepAsync(long id, HttpContext http, RiteDbContext db)
    {
        await ResolveReportsAsync(db, id, Current(http));
        return Results.Ok();
    }

    private static async Task<IResult> SetRemovedAsync(long id, bool remove, HttpContext http, RiteDbContext db)
    {
        var from = remove ? BoardPostState.Visible : BoardPostState.Removed;
        var post = await db.BoardPosts.SingleOrDefaultAsync(p => p.Id == id && p.State == from);
        if (post is null)
        {
            return Results.NotFound();
        }
        await using var transaction = await db.Database.BeginTransactionAsync();
        post.State = remove ? BoardPostState.Removed : BoardPostState.Visible;
        post.RemovedById = remove ? Current(http).Id : null;
        await db.SaveChangesAsync();
        if (remove)
        {
            await ResolveReportsAsync(db, id, Current(http));
        }
        await transaction.CommitAsync();
        return Results.Ok();
    }

    private static Task ResolveReportsAsync(RiteDbContext db, long postId, Account coordinator) =>
        db.BoardReports.Where(r => r.PostId == postId && r.ResolvedById == null)
            .ExecuteUpdateAsync(r => r.SetProperty(x => x.ResolvedById, coordinator.Id));

    private static IQueryable<BoardPost> Unread(RiteDbContext db, Guid accountId) =>
        db.BoardPosts.Where(p => p.State == BoardPostState.Visible && p.AuthorId != accountId &&
            !db.BoardReads.Any(r => r.AccountId == accountId && r.TopicId == p.TopicId && r.LastReadPostId >= p.Id));

    // Null when it doesn't exist or this person may not see it
    private static async Task<FoundTopic?> FindTopicAsync(RiteDbContext db, long id, Account account)
    {
        var opening = await db.BoardPosts.AsNoTracking().SingleOrDefaultAsync(p => p.TopicId == id && p.IsOpening);
        return opening is null || (opening.State == BoardPostState.Removed && !account.IsCoordinator)
            ? null
            : new FoundTopic(await db.BoardTopics.AsNoTracking().SingleAsync(t => t.Id == id), opening);
    }

    private static async Task<BoardPost?> FindPostAsync(RiteDbContext db, long id, Account account)
    {
        var post = await db.BoardPosts.SingleOrDefaultAsync(p => p.Id == id);
        return post is null || await FindTopicAsync(db, post.TopicId, account) is null ? null : post;
    }

    private static async Task AddPostAsync(RiteDbContext db, long topicId, Account account, string text, bool isOpening)
    {
        db.BoardPosts.Add(new BoardPost
        {
            TopicId = topicId,
            AuthorId = account.Id,
            IsOpening = isOpening,
            Text = text.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private static IResult? Invalid(BoardPostRequest request, Account account, bool needsTitle)
    {
        var error =
            string.IsNullOrWhiteSpace(account.Name) ? "name-required"
            : string.IsNullOrWhiteSpace(request.Text) || (needsTitle && string.IsNullOrWhiteSpace(request.Title)) ? "text-required"
            : request.Text.Length > MaxText || (needsTitle && request.Title!.Length > MaxTitle) ? "too-long"
            : null;
        return error is null ? null : Results.BadRequest(new ErrorResponse(error));
    }

    private static async Task<Dictionary<Guid, BoardPerson>> PeopleAsync(RiteDbContext db, IEnumerable<Guid> ids)
    {
        var wanted = ids.Distinct().ToList();
        return await db.Accounts.Where(a => wanted.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => new BoardPerson(a.Name, a.IsCoordinator));
    }

    private sealed record FoundTopic(BoardTopic Topic, BoardPost Opening);
}

public record BoardPerson(string Name, bool IsCoordinator);

public record BoardPostRequest(string? Title, string? Text);

public record BoardReadRequest(long PostId);
