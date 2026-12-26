using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Rite.Api.Accounts;
using Rite.Api.Data;
using Xunit;

namespace Rite.Api.Tests;

public class AccountCommandsTests : IClassFixture<RiteApiFactory>
{
    private readonly RiteApiFactory _factory;

    public AccountCommandsTests(RiteApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient Client, string Email)> RegisteredAsync()
    {
        var email = $"command-{Guid.NewGuid():N}@example.com";
        var client = _factory.CreateClient();
        (await client.PostAsJsonAsync("/api/account/register", new { email, password = "correct-horse" }))
            .EnsureSuccessStatusCode();
        return (client, email);
    }

    private async Task<(int Code, string Output)> RunAsync(params string[] args)
    {
        using var scope = _factory.Services.CreateScope();
        var output = new StringWriter();
        var code = await AccountCommands.RunAsync(args, scope.ServiceProvider.GetRequiredService<RiteDbContext>(), output);
        return (code, output.ToString());
    }

    [Fact]
    public async Task Make_coordinator_grants_access_to_the_review_queue()
    {
        var (client, email) = await RegisteredAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/review/claims")).StatusCode);

        var (code, _) = await RunAsync("make-coordinator", $" {email.ToUpperInvariant()} ");

        Assert.Equal(0, code);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/review/claims")).StatusCode);
    }

    [Fact]
    public async Task Reset_password_replaces_the_old_password()
    {
        var (_, email) = await RegisteredAsync();
        var (code, output) = await RunAsync("reset-password", email);
        var password = output.Split('\n')[0].Trim().Split(' ')[^1];

        Assert.Equal(0, code);
        var client = _factory.CreateClient();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/account/login", new { email, password = "correct-horse" })).StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsJsonAsync("/api/account/login", new { email, password })).StatusCode);
    }

    [Theory]
    [InlineData("make-coordinator")]
    [InlineData("reset-password")]
    public async Task Unknown_email_changes_nothing(string command)
    {
        var (code, output) = await RunAsync(command, "nobody@example.com");
        Assert.Equal(1, code);
        Assert.Contains("Nothing was changed", output);
    }

    [Fact]
    public async Task Repeated_sign_in_attempts_are_limited_per_visitor()
    {
        using var limited = _factory.WithWebHostBuilder(b => b.UseSetting("SignInLimit:Attempts", "3"));
        async Task<HttpResponseMessage> AttemptAsync(string address)
        {
            var client = limited.CreateClient();
            client.DefaultRequestHeaders.Add("CF-Connecting-IP", address);
            return await client.PostAsJsonAsync("/api/account/login", new { email = "x@example.com", password = "wrong" });
        }

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await AttemptAsync("203.0.113.1")).StatusCode);
        }

        var blocked = await AttemptAsync("203.0.113.1");
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.Equal("too-many-attempts", (await blocked.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await AttemptAsync("203.0.113.2")).StatusCode);
    }
}
