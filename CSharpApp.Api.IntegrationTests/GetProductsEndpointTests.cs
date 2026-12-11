using System.Net;
using System.Text.Json;
using CSharpApp.Tests.Shared;
using Xunit;

namespace CSharpApp.Api.IntegrationTests;

public sealed class GetProductsEndpointTests
{
    private const string Url = "/api/v1/getproducts";

    // Checks that product images reach the API response.
    // They used to be always empty: Product.Images had no setter, so the deserializer skipped it.
    [Fact]
    public async Task GetProducts_ReturnsProductsWithImages()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.Products);
        await using var factory = new ApiFactory(upstream);

        using var response = await factory.CreateClient().GetAsync(Url, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var json = JsonDocument.Parse(body);
        Assert.Equal(2, json.RootElement.GetArrayLength());
        Assert.Equal(2, json.RootElement[0].GetProperty("images").GetArrayLength());
    }

    // Checks that the endpoint keeps working after the first call.
    // Every call after the first used to return 500: the service set BaseAddress on a shared HttpClient
    // on each request, which throws once the client has already sent one.
    [Fact]
    public async Task GetProducts_CalledRepeatedly_SucceedsEveryTime()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.Products);
        await using var factory = new ApiFactory(upstream);
        var client = factory.CreateClient();

        for (var call = 0; call < 3; call++)
        {
            using var response = await client.GetAsync(Url, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    // Checks that an upstream failure reaches the caller as a ProblemDetails response.
    // It used to be a 500 with an empty body, or a stack trace page in Development.
    [Fact]
    public async Task GetProducts_WhenUpstreamFails_ReturnsProblemDetails()
    {
        var upstream = new StubHttpMessageHandler("{}", HttpStatusCode.InternalServerError);
        await using var factory = new ApiFactory(upstream);

        using var response = await factory.CreateClient().GetAsync(Url, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
