using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CSharpApp.Tests.Shared;
using Xunit;

namespace CSharpApp.Api.IntegrationTests;

public sealed class MeEndpointTests
{
    private const string Url = "/api/v1/me";

    // Checks the whole flow a caller goes through: log in with the credentials of the upstream test user,
    // then read the profile with the token that login returned.
    [Fact]
    public async Task Me_WithTheTokenFromLogin_ReturnsTheProfile()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.AuthUser);
        await using var factory = new ApiFactory(upstream);
        var client = factory.CreateClient();

        var credentials = new { username = "emilys", password = "emilyspass" };
        using var loginResponse = await client.PostAsJsonAsync("/api/v1/login", credentials, TestContext.Current.CancellationToken);
        var loginBody = await loginResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var login = JsonDocument.Parse(loginBody);
        var accessToken = login.RootElement.GetProperty("accessToken").GetString();

        using var response = await GetAsync(factory, $"Bearer {accessToken}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var profile = JsonDocument.Parse(body);
        Assert.Equal("emilys", profile.RootElement.GetProperty("username").GetString());

        Assert.Equal(2, upstream.Requests.Count);
        Assert.Equal("https://dummyjson.com/auth/login", upstream.Requests[0].RequestUri?.AbsoluteUri);
        using var sent = JsonDocument.Parse(Assert.Single(upstream.RequestBodies));
        Assert.Equal("emilys", sent.RootElement.GetProperty("username").GetString());
        Assert.Equal("emilyspass", sent.RootElement.GetProperty("password").GetString());
        Assert.Equal("https://dummyjson.com/auth/me", upstream.Requests[1].RequestUri?.AbsoluteUri);
        Assert.Equal("Bearer test-access-token", upstream.Requests[1].Headers.Authorization?.ToString());
    }

    // Checks that the caller's token is passed to the upstream API and the profile it answers with is returned.
    // The application does not log in itself: one upstream call, with the caller's token.
    [Fact]
    public async Task Me_WithToken_PassesItUpstreamAndReturnsTheProfile()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.AuthUser);
        await using var factory = new ApiFactory(upstream);

        using var response = await GetAsync(factory, "Bearer test-access-token");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var json = JsonDocument.Parse(body);
        Assert.Equal("emilys", json.RootElement.GetProperty("username").GetString());
        Assert.Equal("Emily", json.RootElement.GetProperty("firstName").GetString());

        var request = Assert.Single(upstream.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://dummyjson.com/auth/me", request.RequestUri?.AbsoluteUri);
        Assert.Equal("Bearer test-access-token", request.Headers.Authorization?.ToString());
    }

    // Checks that the profile is not given out without a Bearer token, and that the upstream API is not even called.
    // The endpoint used to be open: the application logged in itself and answered anyone.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Bearer")]
    [InlineData("Bearer ")]
    [InlineData("Basic ZW1pbHlzOmVtaWx5c3Bhc3M=")]
    [InlineData("test-access-token")]
    public async Task Me_WithoutBearerToken_ReturnsUnauthorizedWithoutCallingUpstream(string? authorization)
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.AuthUser);
        await using var factory = new ApiFactory(upstream);

        using var response = await GetAsync(factory, authorization);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(upstream.Requests);
    }

    // Checks that a token the upstream API does not accept, invalid or expired, gives 401 and not the 500 of an unhandled upstream error.
    [Fact]
    public async Task Me_WhenUpstreamRejectsTheToken_ReturnsUnauthorized()
    {
        var upstream = new StubHttpMessageHandler("""{ "message": "Invalid/Expired Token!" }""", HttpStatusCode.Unauthorized);
        await using var factory = new ApiFactory(upstream);

        using var response = await GetAsync(factory, "Bearer expired-token");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> GetAsync(ApiFactory factory, string? authorization)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Url);
        if (authorization is not null)
        {
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
        }

        var response = await factory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);
        return response;
    }
}
