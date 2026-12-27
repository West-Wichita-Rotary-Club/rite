using System.Threading.RateLimiting;

namespace Rite.Api.Accounts;

// Slows password guessing and bulk registration: a fixed number of attempts per
// visitor address, shared by sign-in and registration.
public static class SignInLimit
{
    public const string Policy = "sign-in";
    private const int DefaultAttempts = 20;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);

    public static void AddSignInLimit(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, token) =>
                await context.HttpContext.Response.WriteAsJsonAsync(new ErrorResponse("too-many-attempts"), token);
            options.AddPolicy(Policy, http => RateLimitPartition.GetFixedWindowLimiter(
                VisitorAddress(http),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = configuration.GetValue("SignInLimit:Attempts", DefaultAttempts),
                    Window = Window
                }));
        });
    }

    // Production sits behind Cloudflare, so the connection's own address is
    // Cloudflare's and would put every visitor in one group.
    internal static string VisitorAddress(HttpContext http) =>
        http.Request.Headers["CF-Connecting-IP"].FirstOrDefault()
        ?? http.Connection.RemoteIpAddress?.ToString()
        ?? "unknown";
}
