using System.Net;
using System.Text;
using System.Text.Json;
using CSharpApp.Tests.Shared;
using Xunit;

namespace CSharpApp.Api.IntegrationTests;

public sealed class CreateProductEndpointTests
{
    private const string Url = "/api/v1/createproduct";
    private const string CreatedJson = """{ "id": 195, "title": "Phone", "price": 9.99 }""";

    // Checks that a valid product is sent to the upstream API and its answer, with the new id, is returned as 201.
    [Fact]
    public async Task CreateProduct_SendsProductUpstreamAndReturnsCreated()
    {
        var upstream = new StubHttpMessageHandler(CreatedJson, HttpStatusCode.Created);
        await using var factory = new ApiFactory(upstream);

        using var response = await PostAsync(factory, """{ "title": "Phone", "price": 9.99 }""");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var created = JsonDocument.Parse(body);
        Assert.Equal(195, created.RootElement.GetProperty("id").GetInt32());

        var request = Assert.Single(upstream.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://dummyjson.com/products/add", request.RequestUri?.AbsoluteUri);
        using var sent = JsonDocument.Parse(Assert.Single(upstream.RequestBodies));
        Assert.Equal("Phone", sent.RootElement.GetProperty("title").GetString());
        Assert.Equal(9.99m, sent.RootElement.GetProperty("price").GetDecimal());
    }

    // Checks that an invalid product is rejected with 400 before the upstream API is called.
    // The upstream API validates nothing: it answers 201 even to an empty object.
    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{ "price": 9.99 }""")]
    [InlineData("""{ "title": "", "price": 9.99 }""")]
    [InlineData("""{ "title": "   ", "price": 9.99 }""")]
    [InlineData("""{ "title": "Phone" }""")]
    [InlineData("""{ "title": "Phone", "price": 0 }""")]
    [InlineData("""{ "title": "Phone", "price": -1 }""")]
    [InlineData("""{ "title": "Phone", "price": "cheap" }""")]
    [InlineData("""{ not json""")]
    public async Task CreateProduct_WhenRequestIsInvalid_ReturnsBadRequestWithoutCallingUpstream(string json)
    {
        var upstream = new StubHttpMessageHandler(CreatedJson, HttpStatusCode.Created);
        await using var factory = new ApiFactory(upstream);

        using var response = await PostAsync(factory, json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(upstream.Requests);
    }

    // Checks that the 400 response names every invalid field, so the caller can fix the request in one go.
    [Fact]
    public async Task CreateProduct_WhenRequestIsInvalid_ListsErrorsPerField()
    {
        var upstream = new StubHttpMessageHandler(CreatedJson, HttpStatusCode.Created);
        await using var factory = new ApiFactory(upstream);

        using var response = await PostAsync(factory, """{}""");

        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var problem = JsonDocument.Parse(body);
        var errors = problem.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("Title", out _));
        Assert.True(errors.TryGetProperty("Price", out _));
    }

    private static Task<HttpResponseMessage> PostAsync(ApiFactory factory, string json)
    {
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        return factory.CreateClient().PostAsync(Url, content, TestContext.Current.CancellationToken);
    }
}
