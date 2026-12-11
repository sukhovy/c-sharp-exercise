using System.Net;
using CSharpApp.Application.Products;
using CSharpApp.Core.Settings;
using CSharpApp.Tests.Shared;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Xunit;

namespace CSharpApp.Application.UnitTests;

public sealed class ProductsServiceTests
{
    private readonly FakeLogger<ProductsService> _logger = new();

    // Checks that one call writes one log line with the number of products.
    // It used to write a line per product: 194 lines for every request.
    [Fact]
    public async Task GetProducts_LogsFetchedCountOnce()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.Products);

        await CreateService(upstream).GetProducts(TestContext.Current.CancellationToken);

        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(LogLevel.Information, record.Level);
        Assert.Equal("Fetched 2 products", record.Message);
    }

    // Checks that an upstream error still surfaces as an exception.
    // The response used to be buffered into a string (about 300 KB) before parsing; it is now read as a stream
    // by GetFromJsonAsync, and this guards the status check that the explicit EnsureSuccessStatusCode did before.
    [Fact]
    public async Task GetProducts_WhenUpstreamReturnsError_Throws()
    {
        var upstream = new StubHttpMessageHandler("""{ "message": "failed" }""", HttpStatusCode.InternalServerError);

        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => CreateService(upstream).GetProducts(TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.InternalServerError, exception.StatusCode);
    }

    // Checks that one product is requested by its id and read from the response.
    [Fact]
    public async Task GetProduct_ReturnsProductFromUpstream()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.Product);

        var product = await CreateService(upstream).GetProduct(1, TestContext.Current.CancellationToken);

        Assert.Equal("Essence Mascara Lash Princess", product?.Title);
        var request = Assert.Single(upstream.Requests);
        Assert.Equal("https://upstream.test/products/1", request.RequestUri?.AbsoluteUri);
    }

    // Checks that an unknown id is "no product" and not an error: the upstream API answers 404 for it.
    [Fact]
    public async Task GetProduct_WhenUpstreamReturnsNotFound_ReturnsNull()
    {
        var upstream = new StubHttpMessageHandler("""{ "message": "Product with id '0' not found" }""", HttpStatusCode.NotFound);

        var product = await CreateService(upstream).GetProduct(0, TestContext.Current.CancellationToken);

        Assert.Null(product);
    }

    private ProductsService CreateService(StubHttpMessageHandler upstream)
    {
        var settings = new RestApiSettings { Products = "products", Product = "products" };
        return new ProductsService(new StubHttpClientFactory(upstream), Options.Create(settings), _logger);
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(handler, disposeHandler: false) { BaseAddress = new Uri("https://upstream.test/") };
    }
}
