using System.Net;
using System.Text;
using System.Text.Json;
using CSharpApp.Tests.Shared;
using Xunit;

namespace CSharpApp.Api.IntegrationTests;

public sealed class LoginEndpointTests
{
    private const string Url = "/api/v1/login";

    // Checks that the caller's credentials are sent to the upstream API and only the access token comes back:
    // the upstream login response also carries the profile and a refresh token.
    [Fact]
    public async Task Login_SendsCredentialsUpstreamAndReturnsOnlyTheAccessToken()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.AuthUser);
        await using var factory = new ApiFactory(upstream);

        using var response = await PostAsync(factory, """{ "username": "emilys", "password": "emilyspass" }""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var json = JsonDocument.Parse(body);
        var property = Assert.Single(json.RootElement.EnumerateObject());
        Assert.Equal("accessToken", property.Name);
        Assert.Equal("test-access-token", property.Value.GetString());

        var request = Assert.Single(upstream.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://dummyjson.com/auth/login", request.RequestUri?.AbsoluteUri);
        using var sent = JsonDocument.Parse(Assert.Single(upstream.RequestBodies));
        Assert.Equal("emilys", sent.RootElement.GetProperty("username").GetString());
        Assert.Equal("emilyspass", sent.RootElement.GetProperty("password").GetString());
    }

    // Checks that credentials the upstream API does not accept give 401, not the 500 of an unhandled upstream error.
    [Fact]
    public async Task Login_WhenUpstreamRejectsCredentials_ReturnsUnauthorized()
    {
        var upstream = new StubHttpMessageHandler("""{ "message": "Invalid credentials" }""", HttpStatusCode.BadRequest);
        await using var factory = new ApiFactory(upstream);

        using var response = await PostAsync(factory, """{ "username": "emilys", "password": "wrong" }""");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Checks that a request without a username or a password is rejected with 400 before the upstream API is called.
    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{ "username": "emilys" }""")]
    [InlineData("""{ "password": "emilyspass" }""")]
    [InlineData("""{ "username": "", "password": "emilyspass" }""")]
    [InlineData("""{ "username": "emilys", "password": "   " }""")]
    [InlineData("""{ not json""")]
    public async Task Login_WhenRequestIsInvalid_ReturnsBadRequestWithoutCallingUpstream(string json)
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.AuthUser);
        await using var factory = new ApiFactory(upstream);

        using var response = await PostAsync(factory, json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(upstream.Requests);
    }

    private static Task<HttpResponseMessage> PostAsync(ApiFactory factory, string json)
    {
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        return factory.CreateClient().PostAsync(Url, content, TestContext.Current.CancellationToken);
    }
}
