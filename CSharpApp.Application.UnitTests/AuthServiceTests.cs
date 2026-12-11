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
    // Checks that a login the upstream API accepts gives its access token.
    [Fact]
    public async Task Login_ReturnsTheAccessToken()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.AuthUser);

        var login = await CreateService(upstream).Login("emilys", "emilyspass", TestContext.Current.CancellationToken);

        Assert.Equal("test-access-token", login?.AccessToken);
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

    private static AuthService CreateService(StubHttpMessageHandler upstream)
    {
        var settings = new RestApiSettings { Auth = "auth/login", Me = "auth/me" };
        return new AuthService(new StubHttpClientFactory(upstream), Options.Create(settings));
    }

    // Checks the whole flow: log in with the configured credentials, then read the profile with the token from that login.
    [Fact]
    public async Task GetProfile_LogsInAndSendsTheTokenAsBearer()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.AuthUser);
        var settings = new RestApiSettings
        {
            Auth = "auth/login",
            Me = "auth/me",
            Username = "emilys",
            Password = "emilyspass",
        };
        var service = new AuthService(new StubHttpClientFactory(upstream), Options.Create(settings));

        var profile = await service.GetProfile(TestContext.Current.CancellationToken);

        Assert.Equal("emilys", profile.Username);
        Assert.Equal(2, upstream.Requests.Count);

        var login = upstream.Requests[0];
        Assert.Equal(HttpMethod.Post, login.Method);
        Assert.Equal("https://upstream.test/auth/login", login.RequestUri?.AbsoluteUri);
        using var credentials = JsonDocument.Parse(Assert.Single(upstream.RequestBodies));
        Assert.Equal("emilys", credentials.RootElement.GetProperty("username").GetString());
        Assert.Equal("emilyspass", credentials.RootElement.GetProperty("password").GetString());

        var me = upstream.Requests[1];
        Assert.Equal(HttpMethod.Get, me.Method);
        Assert.Equal("https://upstream.test/auth/me", me.RequestUri?.AbsoluteUri);
        Assert.Equal("Bearer test-access-token", me.Headers.Authorization?.ToString());
    }
}
