using System.Net;
using System.Net.Http.Json;
using CSharpApp.Api.Configuration;
using CSharpApp.Tests.Shared;
using Xunit;

namespace CSharpApp.Api.IntegrationTests;

public sealed class RateLimitingTests
{
    // Checks that login attempts are limited, and with the stricter limit of login, not the one of the whole API:
    // nothing else stops password guessing, and every attempt costs a call to the upstream API.
    [Fact]
    public async Task Login_AfterTheLimit_ReturnsTooManyRequestsWithoutCallingUpstream()
    {
        var upstream = new StubHttpMessageHandler("""{ "message": "Invalid credentials" }""", HttpStatusCode.BadRequest);
        await using var factory = new ApiFactory(upstream);
        var client = factory.CreateClient();
        var credentials = new { username = "emilys", password = "wrong" };

        for (var attempt = 0; attempt < RateLimitingConfiguration.LoginRequestsPerMinute; attempt++)
        {
            using var allowed = await client.PostAsJsonAsync("/api/v1/login", credentials, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        using var rejected = await client.PostAsJsonAsync("/api/v1/login", credentials, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        Assert.Equal(RateLimitingConfiguration.LoginRequestsPerMinute, upstream.Requests.Count);
    }

    // Checks that the other endpoints are limited too: every request to them costs a call to the upstream API,
    // and its quota is shared by all our callers.
    [Fact]
    public async Task Api_AfterTheLimit_ReturnsTooManyRequestsWithoutCallingUpstream()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.CategoryList);
        await using var factory = new ApiFactory(upstream);
        var client = factory.CreateClient();

        for (var request = 0; request < RateLimitingConfiguration.ApiRequestsPerMinute; request++)
        {
            using var allowed = await client.GetAsync("/api/v1/getcategorylist", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        using var rejected = await client.GetAsync("/api/v1/getcategorylist", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        Assert.Equal(RateLimitingConfiguration.ApiRequestsPerMinute, upstream.Requests.Count);
    }

    // Checks that the health checks are not limited: a probe that gets 429 would take a healthy instance out of service.
    [Fact]
    public async Task Live_IsNotLimited()
    {
        var upstream = new StubHttpMessageHandler("{}");
        await using var factory = new ApiFactory(upstream);
        var client = factory.CreateClient();

        for (var request = 0; request <= RateLimitingConfiguration.ApiRequestsPerMinute; request++)
        {
            using var response = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
