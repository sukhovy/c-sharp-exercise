using System.Net;
using System.Text.Json;
using CSharpApp.Tests.Shared;
using Xunit;

namespace CSharpApp.Api.IntegrationTests;

public sealed class CategoriesEndpointTests
{
    // Checks that categories are returned with their slug, name and url.
    [Fact]
    public async Task GetCategories_ReturnsCategories()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.Categories);
        await using var factory = new ApiFactory(upstream);

        using var json = await GetJsonAsync(factory, "/api/v1/getcategories");

        Assert.Equal(2, json.RootElement.GetArrayLength());
        Assert.Equal("beauty", json.RootElement[0].GetProperty("slug").GetString());
        Assert.Equal("https://dummyjson.com/products/categories", RequestedUri(upstream));
    }

    // Checks that the category list is returned as plain slugs.
    [Fact]
    public async Task GetCategoryList_ReturnsSlugs()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.CategoryList);
        await using var factory = new ApiFactory(upstream);

        using var json = await GetJsonAsync(factory, "/api/v1/getcategorylist");

        Assert.Equal("beauty", json.RootElement[0].GetString());
        Assert.Equal("https://dummyjson.com/products/category-list", RequestedUri(upstream));
    }

    // Checks that the products of one category are returned as a plain list, without the upstream paging envelope.
    [Fact]
    public async Task GetProductsByCategory_ReturnsProductsOfTheCategory()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.Products);
        await using var factory = new ApiFactory(upstream);

        using var json = await GetJsonAsync(factory, "/api/v1/getproductsbycategory/beauty");

        Assert.Equal(2, json.RootElement.GetArrayLength());
        Assert.Equal("https://dummyjson.com/products/category/beauty?limit=0", RequestedUri(upstream));
    }

    // Checks that an unknown category gives an empty list, as the upstream API does: it answers 200, not 404.
    [Fact]
    public async Task GetProductsByCategory_WhenCategoryDoesNotExist_ReturnsEmptyList()
    {
        var upstream = new StubHttpMessageHandler("""{ "products": [], "total": 0, "skip": 0, "limit": 0 }""");
        await using var factory = new ApiFactory(upstream);

        using var json = await GetJsonAsync(factory, "/api/v1/getproductsbycategory/nope");

        Assert.Equal(0, json.RootElement.GetArrayLength());
    }

    private static string? RequestedUri(StubHttpMessageHandler upstream) =>
        Assert.Single(upstream.Requests).RequestUri?.AbsoluteUri;

    private static async Task<JsonDocument> GetJsonAsync(ApiFactory factory, string url)
    {
        using var response = await factory.CreateClient().GetAsync(url, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return JsonDocument.Parse(body);
    }
}
