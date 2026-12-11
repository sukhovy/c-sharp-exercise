using CSharpApp.Application.Categories;
using CSharpApp.Core.Settings;
using CSharpApp.Tests.Shared;
using Microsoft.Extensions.Options;
using Xunit;

namespace CSharpApp.Application.UnitTests;

public sealed class CategoriesServiceTests
{
    // Checks that categories are read with all three fields from the configured address.
    [Fact]
    public async Task GetCategories_ReturnsCategoriesFromUpstream()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.Categories);

        var categories = await CreateService(upstream).GetCategories(TestContext.Current.CancellationToken);

        Assert.Equal(2, categories.Count);
        var first = categories.First();
        Assert.Equal("beauty", first.Slug);
        Assert.Equal("Beauty", first.Name);
        Assert.Equal("https://dummyjson.com/products/category/beauty", first.Url);
        Assert.Equal("https://upstream.test/products/categories", RequestedUri(upstream));
    }

    // Checks that the category list is read as plain slugs from its own address.
    [Fact]
    public async Task GetCategoryList_ReturnsSlugsFromUpstream()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.CategoryList);

        var slugs = await CreateService(upstream).GetCategoryList(TestContext.Current.CancellationToken);

        Assert.Equal(["beauty", "fragrances"], slugs);
        Assert.Equal("https://upstream.test/products/category-list", RequestedUri(upstream));
    }

    // Checks that all products of a category are requested: without limit=0 the upstream API returns only the first page.
    [Fact]
    public async Task GetProductsByCategory_RequestsAllProductsOfTheCategory()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.Products);

        var products = await CreateService(upstream).GetProductsByCategory("beauty", TestContext.Current.CancellationToken);

        Assert.Equal(2, products.Count);
        Assert.Equal("https://upstream.test/products/category/beauty?limit=0", RequestedUri(upstream));
    }

    // Checks that the slug cannot change the upstream address: it comes from the caller and is escaped.
    [Fact]
    public async Task GetProductsByCategory_EscapesTheSlug()
    {
        var upstream = new StubHttpMessageHandler(UpstreamJson.Products);

        await CreateService(upstream).GetProductsByCategory("a/b?c", TestContext.Current.CancellationToken);

        Assert.Equal("https://upstream.test/products/category/a%2Fb%3Fc?limit=0", RequestedUri(upstream));
    }

    private static string? RequestedUri(StubHttpMessageHandler upstream) =>
        Assert.Single(upstream.Requests).RequestUri?.AbsoluteUri;

    private static CategoriesService CreateService(StubHttpMessageHandler upstream)
    {
        var settings = new RestApiSettings
        {
            Categories = "products/categories",
            CategoryList = "products/category-list",
            ProductsByCategory = "products/category",
        };
        return new CategoriesService(new StubHttpClientFactory(upstream), Options.Create(settings));
    }
}
