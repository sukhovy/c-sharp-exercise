namespace CSharpApp.Application.Products;

public sealed class ProductsService(
    IHttpClientFactory httpClientFactory,
    IOptions<RestApiSettings> restApiSettings,
    ILogger<ProductsService> logger) : IProductsService
{
    public async Task<IReadOnlyCollection<Product>> GetProducts(CancellationToken cancellationToken)
    {
        var httpClient = CreateClient();
        // GetFromJsonAsync throws HttpRequestException on a non-success status and reads the body as a stream.
        var response = await httpClient.GetFromJsonAsync<ProductsResponse>(restApiSettings.Value.Products, cancellationToken);
        var res = response?.Products ?? [];
        logger.LogInformation("Fetched {Count} products", res.Count);
        return res.AsReadOnly();
    }

    public async Task<Product?> GetProduct(int id, CancellationToken cancellationToken)
    {
        var httpClient = CreateClient();
        var path = $"{restApiSettings.Value.Product}/{id}";
        using var response = await httpClient.GetAsync(path, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        // The upstream API answers 404 for an id it does not know. That is "no such product", not a failure.
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Product>(cancellationToken);
    }

    public async Task<Product> CreateProduct(Product product, CancellationToken cancellationToken)
    {
        var httpClient = CreateClient();
        var path = $"{restApiSettings.Value.Product}/add";
        using var response = await httpClient.PostAsJsonAsync(path, product, cancellationToken);
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<Product>(cancellationToken);
        return created ?? throw new InvalidOperationException("The upstream API returned no product for a successful create.");
    }

    // Created per call: this service is a singleton, a cached client would pin its handler and miss DNS changes.
    private HttpClient CreateClient() => httpClientFactory.CreateClient(RestApiSettings.HttpClientName);
}
