using System.Net;
using System.Text.Json;
using CSharpApp.Tests.Shared;
using Xunit;

namespace CSharpApp.Api.IntegrationTests;

public sealed class MeEndpointTests
{
    // Checks that the profile of the configured user is returned to a caller that sends no token.
    [Fact]
    public async Task Me_ReturnsTheProfile()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.AuthUser);
        await using var factory = new ApiFactory(upstream);

        using var response = await factory.CreateClient().GetAsync("/api/v1/me", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var json = JsonDocument.Parse(body);
        Assert.Equal("emilys", json.RootElement.GetProperty("username").GetString());
        Assert.Equal("Emily", json.RootElement.GetProperty("firstName").GetString());
    }
}
