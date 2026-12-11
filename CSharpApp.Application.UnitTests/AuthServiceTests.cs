using System.Net;
using System.Text.Json;
using CSharpApp.Application.Auth;
using CSharpApp.Core.Settings;
using CSharpApp.Tests.Shared;
using Microsoft.Extensions.Options;
using Xunit;

namespace CSharpApp.Application.UnitTests;

public sealed class AuthServiceTests
{
    // Checks that the given credentials are sent to the upstream login address and its access token is returned.
    [Fact]
    public async Task Login_SendsTheCredentialsAndReturnsTheAccessToken()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.AuthUser);

        var login = await CreateService(upstream).Login("emilys", "emilyspass", TestContext.Current.CancellationToken);

        Assert.Equal("test-access-token", login?.AccessToken);
        var request = Assert.Single(upstream.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://upstream.test/auth/login", request.RequestUri?.AbsoluteUri);
        using var credentials = JsonDocument.Parse(Assert.Single(upstream.RequestBodies));
        Assert.Equal("emilys", credentials.RootElement.GetProperty("username").GetString());
        Assert.Equal("emilyspass", credentials.RootElement.GetProperty("password").GetString());
    }

    // Checks that rejected credentials are "not logged in" and not an error: the upstream API answers 400 for them.
    [Fact]
    public async Task Login_WhenUpstreamRejectsCredentials_ReturnsNull()
    {
        var upstream = new StubHttpMessageHandler("""{ "message": "Invalid credentials" }""", HttpStatusCode.BadRequest);

        var login = await CreateService(upstream).Login("emilys", "wrong", TestContext.Current.CancellationToken);

        Assert.Null(login);
    }

    // Checks that an upstream failure during login still surfaces as an exception and is not mistaken for rejected credentials.
    [Fact]
    public async Task Login_WhenUpstreamFails_Throws()
    {
        var upstream = new StubHttpMessageHandler("{}", HttpStatusCode.InternalServerError);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(upstream).Login("emilys", "emilyspass", TestContext.Current.CancellationToken));
    }

    // Checks that the profile is read with the given token and without a login of the application's own.
    [Fact]
    public async Task GetProfile_SendsTheTokenAsBearer()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.AuthUser);

        var profile = await CreateService(upstream).GetProfile("test-access-token", TestContext.Current.CancellationToken);

        Assert.Equal("emilys", profile?.Username);
        var request = Assert.Single(upstream.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://upstream.test/auth/me", request.RequestUri?.AbsoluteUri);
        Assert.Equal("Bearer test-access-token", request.Headers.Authorization?.ToString());
    }

    // Checks that a token the upstream API does not accept is "no profile" and not an error: it answers 401 for it.
    [Fact]
    public async Task GetProfile_WhenUpstreamRejectsTheToken_ReturnsNull()
    {
        var upstream = new StubHttpMessageHandler("""{ "message": "Invalid/Expired Token!" }""", HttpStatusCode.Unauthorized);

        var profile = await CreateService(upstream).GetProfile("expired-token", TestContext.Current.CancellationToken);

        Assert.Null(profile);
    }

    private static AuthService CreateService(StubHttpMessageHandler upstream)
    {
        var settings = new RestApiSettings { Auth = "auth/login", Me = "auth/me" };
        return new AuthService(new StubHttpClientFactory(upstream), Options.Create(settings));
    }
}
