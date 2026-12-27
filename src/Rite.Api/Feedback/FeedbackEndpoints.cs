using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Rite.Api.Accounts;
using Rite.Api.Data;

namespace Rite.Api.Feedback;

// Questions, problems and ideas from anyone, signed in or not, because people who
// can't sign in need help most. Kept in a private inbox for coordinators.
public static class FeedbackEndpoints
{
    private const string SendingLimit = "feedback";
    private const long MaxRequestBytes = 64 * 1024;
    private const int MaxMessage = 5000;
    private const int MaxEmail = 256;
    private const int MaxDetail = 300;
    private const int InboxLength = 500;

    public static void AddFeedbackLimit(this IServiceCollection services, IConfiguration configuration) =>
        services.Configure<RateLimiterOptions>(options => options.AddPolicy(SendingLimit, http =>
            RateLimitPartition.GetFixedWindowLimiter(
                SignInLimit.VisitorAddress(http),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = configuration.GetValue("FeedbackLimit:Messages", 5),
                    Window = TimeSpan.FromMinutes(10)
                })));

    public static void MapFeedbackEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/feedback").WithTags("Feedback");
        group.MapPost("/", SendAsync).WithName("SendFeedback")
            .WithSummary("Send a question, problem or idea to the coordinators")
            .RequireRateLimiting(SendingLimit)
            .WithMetadata(new RequestSizeLimitAttribute(MaxRequestBytes));

        var inbox = group.MapGroup("").RequireAuthorization().AddEndpointFilter(RequireCoordinatorAsync);
        inbox.MapGet("/", ListAsync).WithName("ListFeedback")
            .WithSummary("The latest feedback, newest first (coordinator-only)");
        inbox.MapPost("/{id:long}/status", SetStatusAsync).WithName("SetFeedbackStatus")
            .WithSummary("Mark feedback as new, inprogress or done (coordinator-only)");
        inbox.MapDelete("/{id:long}", DeleteAsync).WithName("DeleteFeedback")
            .WithSummary("Delete feedback for good (coordinator-only)");
    }

    private static async Task<IResult> SendAsync(FeedbackRequest request, HttpContext http, RiteDbContext db)
    {
        // A field people can't see; only a program fills it in. It is told all went well.
        if (!string.IsNullOrEmpty(request.Website))
        {
            return Results.Ok();
        }
        var message = request.Message?.Trim() ?? "";
        var email = request.Email?.Trim() ?? "";
        if (Parse<FeedbackKind>(request.Kind) is not { } kind || message.Length == 0)
        {
            return Results.BadRequest(new ErrorResponse("message-required"));
        }
        if (message.Length > MaxMessage)
        {
            return Results.BadRequest(new ErrorResponse("too-long"));
        }
        if (email.Length > 0 && (email.Length > MaxEmail || !email.Contains('@') || email.Any(char.IsWhiteSpace)))
        {
            return Results.BadRequest(new ErrorResponse("invalid-email"));
        }

        db.Feedback.Add(new FeedbackItem
        {
            Kind = kind,
            Message = message,
            Email = email,
            Page = request.Page?.StartsWith('/') == true ? Shorten(request.Page) : "",
            Language = request.Language == "es" ? "es" : "en",
            Browser = Shorten(http.Request.Headers.UserAgent.ToString()),
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        return Results.Ok();
    }

    private static async Task<IResult> ListAsync(HttpContext http, RiteDbContext db)
    {
        http.Response.Headers.CacheControl = "no-store";
        var items = await db.Feedback.AsNoTracking().OrderByDescending(f => f.Id).Take(InboxLength).ToListAsync();
        return Results.Ok(items.Select(f => new
        {
            f.Id,
            kind = f.Kind.ToString().ToLowerInvariant(),
            status = f.Status.ToString().ToLowerInvariant(),
            f.Message,
            f.Email,
            f.Page,
            f.Language,
            f.Browser,
            f.CreatedAt
        }));
    }

    private static async Task<IResult> SetStatusAsync(long id, FeedbackStatusRequest request, RiteDbContext db)
    {
        if (Parse<FeedbackStatus>(request.Status) is not { } status)
        {
            return Results.BadRequest(new ErrorResponse("unknown-status"));
        }
        var changed = await db.Feedback.Where(f => f.Id == id)
            .ExecuteUpdateAsync(f => f.SetProperty(x => x.Status, status));
        return changed == 0 ? Results.NotFound() : Results.Ok();
    }

    private static async Task<IResult> DeleteAsync(long id, RiteDbContext db) =>
        await db.Feedback.Where(f => f.Id == id).ExecuteDeleteAsync() == 0 ? Results.NotFound() : Results.Ok();

    private static async ValueTask<object?> RequireCoordinatorAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var account = await AccountEndpoints.CurrentAccountAsync(http, http.RequestServices.GetRequiredService<RiteDbContext>());
        if (account is null)
        {
            return Results.Unauthorized();
        }
        return account.IsCoordinator ? await next(context) : Results.Forbid();
    }

    private static T? Parse<T>(string? value) where T : struct, Enum =>
        Enum.TryParse<T>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) ? parsed : null;

    private static string Shorten(string value) => value.Length <= MaxDetail ? value : value[..MaxDetail];
}

public record FeedbackRequest(
    string? Kind, string? Message, string? Email, string? Page, string? Language, string? Website);

public record FeedbackStatusRequest(string? Status);
