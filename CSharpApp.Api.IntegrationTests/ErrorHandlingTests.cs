using System.Net;
using System.Text;
using CSharpApp.Tests.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CSharpApp.Api.IntegrationTests;

public sealed class ErrorHandlingTests
{
    private const string Url = "/api/v1/getproducts";

    // Checks that an error of the upstream API reaches the caller as 502 with a ProblemDetails body.
    // It used to be 500, which says the fault is ours.
    [Fact]
    public async Task WhenUpstreamFails_ReturnsBadGateway()
    {
        var upstream = new StubHttpMessageHandler("{}", HttpStatusCode.InternalServerError);
        await using var factory = new ApiFactory(upstream);

        using var response = await factory.CreateClient().GetAsync(Url, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // Checks that an upstream API that does not answer in time gives 504.
    [Fact]
    public async Task WhenUpstreamDoesNotAnswer_ReturnsGatewayTimeout()
    {
        var upstream = new StubHttpMessageHandler("{}") { Delay = Timeout.InfiniteTimeSpan };
        await using var factory = new ApiFactory(upstream);
        await using var withShortTimeouts = WithSettings(factory, ("AttemptTimeout", "00:00:00.050"));

        using var response = await withShortTimeouts.CreateClient().GetAsync(Url, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.GatewayTimeout, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // Checks that once the upstream API keeps failing, the circuit breaker stops calling it and the caller gets 503.
    // The breaker opens after 100 calls in its sampling window; a failed GET makes three.
    [Fact]
    public async Task WhenUpstreamKeepsFailing_StopsCallingItAndReturnsServiceUnavailable()
    {
        var upstream = new StubHttpMessageHandler("{}", HttpStatusCode.InternalServerError);
        await using var factory = new ApiFactory(upstream);
        await using var withShortPauses = WithSettings(factory, ("SleepDuration", "1"));
        var client = withShortPauses.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var request = 0; request < 40; request++)
        {
            using var response = await client.GetAsync(Url, TestContext.Current.CancellationToken);
            statuses.Add(response.StatusCode);
        }

        Assert.Equal(HttpStatusCode.BadGateway, statuses[0]);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, statuses[^1]);
        Assert.True(upstream.Requests.Count < 40 * 3);
    }

    // Checks that a fault of ours stays 500 and is not reported as a failure of the upstream API.
    // Here the upstream API answers a create with success but without a product.
    [Fact]
    public async Task WhenTheFaultIsNotAnUpstreamFailure_ReturnsInternalServerError()
    {
        var upstream = new StubHttpMessageHandler("null", HttpStatusCode.Created);
        await using var factory = new ApiFactory(upstream);
        var product = new StringContent("""{ "title": "Phone", "price": 9.99 }""", Encoding.UTF8, "application/json");

        using var response = await factory.CreateClient().PostAsync("/api/v1/createproduct", product, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // Checks that a response the endpoint sends without a body still tells the caller what happened:
    // an unknown product, a missing token and an id that is not a number all get a ProblemDetails body.
    [Theory]
    [InlineData("/api/v1/getproduct/0", HttpStatusCode.NotFound)]
    [InlineData("/api/v1/me", HttpStatusCode.Unauthorized)]
    [InlineData("/api/v1/getproduct/abc", HttpStatusCode.BadRequest)]
    public async Task WhenTheResponseHasNoBody_ReturnsProblemDetails(string url, HttpStatusCode expected)
    {
        var upstream = new StubHttpMessageHandler("""{ "message": "Product with id '0' not found" }""", HttpStatusCode.NotFound);
        await using var factory = new ApiFactory(upstream);

        using var response = await factory.CreateClient().GetAsync(url, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // The same application with some of its HTTP client settings replaced, so a test does not wait for the real ones.
    private static WebApplicationFactory<Program> WithSettings(ApiFactory factory, params (string Name, string Value)[] settings) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(
                settings.Select(setting => KeyValuePair.Create<string, string?>($"HttpClientSettings:{setting.Name}", setting.Value)))));
}
