using System.Text.Json;
using CSharpApp.Application.Auth;
using CSharpApp.Core.Settings;
using CSharpApp.Tests.Shared;
using Microsoft.Extensions.Options;
using Xunit;

namespace CSharpApp.Application.UnitTests;

public sealed class AuthServiceTests
{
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
