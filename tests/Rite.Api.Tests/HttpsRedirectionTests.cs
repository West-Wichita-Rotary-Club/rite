using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Rite.Api.Tests;

// Production must never serve the site (and its login) over plain HTTP;
// Development deliberately stays on HTTP for local runs and the Vite proxy.
public sealed class HttpsRedirectionTests : IDisposable
{
    private readonly RiteApiFactory _factory = new();

    [Fact]
    public async Task Production_redirects_plain_http_to_https()
    {
        using var production = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("https_port", "443");
        });
        var client = production.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.Equal("https://localhost/health", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Development_serves_plain_http_without_redirect()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public void Dispose() => _factory.Dispose();
}
