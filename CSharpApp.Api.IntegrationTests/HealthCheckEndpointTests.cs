using System.Net;
using CSharpApp.Tests.Shared;
using Xunit;

namespace CSharpApp.Api.IntegrationTests;

public sealed class HealthCheckEndpointTests
{
    // Checks that liveness reports only the process itself.
    // If it depended on the upstream API, an upstream outage would get healthy instances restarted.
    [Fact]
    public async Task Live_WhenUpstreamIsDown_ReturnsOkWithoutCallingUpstream()
    {
        var upstream = new StubHttpMessageHandler("{}", HttpStatusCode.ServiceUnavailable);
        await using var factory = new ApiFactory(upstream);

        using var response = await factory.CreateClient().GetAsync("/health/live", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(upstream.Requests);
    }

    // Checks that readiness is reported when the upstream API answers.
    [Fact]
    public async Task Ready_WhenUpstreamIsUp_ReturnsOk()
    {
        var upstream = new StubHttpMessageHandler("{}");
        await using var factory = new ApiFactory(upstream);

        using var response = await factory.CreateClient().GetAsync("/health/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Checks that readiness fails when the upstream API does: without it this API cannot serve anything.
    [Fact]
    public async Task Ready_WhenUpstreamIsDown_ReturnsServiceUnavailable()
    {
        var upstream = new StubHttpMessageHandler("{}", HttpStatusCode.ServiceUnavailable);
        await using var factory = new ApiFactory(upstream);

        using var response = await factory.CreateClient().GetAsync("/health/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
}
