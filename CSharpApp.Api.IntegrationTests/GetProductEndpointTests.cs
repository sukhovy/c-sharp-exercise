using System.Net;
using System.Text.Json;
using CSharpApp.Tests.Shared;
using Xunit;

namespace CSharpApp.Api.IntegrationTests;

public sealed class GetProductEndpointTests
{
    // Checks that one product is returned by its id.
    [Fact]
    public async Task GetProduct_ReturnsProduct()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.Product);
        await using var factory = new ApiFactory(upstream);

        using var response = await factory.CreateClient().GetAsync("/api/v1/getproduct/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var json = JsonDocument.Parse(body);
        Assert.Equal(1, json.RootElement.GetProperty("id").GetInt32());
        var request = Assert.Single(upstream.Requests);
        Assert.Equal("https://dummyjson.com/products/1", request.RequestUri?.AbsoluteUri);
    }

    // Checks that an id the upstream API does not know gives 404, not the 500 of an unhandled upstream error.
    [Fact]
    public async Task GetProduct_WhenProductDoesNotExist_ReturnsNotFound()
    {
        var upstream = new StubHttpMessageHandler("""{ "message": "Product with id '0' not found" }""", HttpStatusCode.NotFound);
        await using var factory = new ApiFactory(upstream);

        using var response = await factory.CreateClient().GetAsync("/api/v1/getproduct/0", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Checks that an id that is not a number is rejected before the upstream API is called.
    [Fact]
    public async Task GetProduct_WhenIdIsNotANumber_ReturnsBadRequestWithoutCallingUpstream()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.Product);
        await using var factory = new ApiFactory(upstream);

        using var response = await factory.CreateClient().GetAsync("/api/v1/getproduct/abc", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(upstream.Requests);
    }
}
