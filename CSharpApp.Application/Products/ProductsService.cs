namespace CSharpApp.Application.Products;

public sealed class ProductsService(
    IHttpClientFactory httpClientFactory,
    IOptions<RestApiSettings> restApiSettings,
    ILogger<ProductsService> logger) : IProductsService
{
    public async Task<IReadOnlyCollection<Product>> GetProducts(CancellationToken cancellationToken)
    {
        // Created per call: this service is a singleton, a cached client would pin its handler and miss DNS changes.
        var httpClient = httpClientFactory.CreateClient(RestApiSettings.HttpClientName);
        // GetFromJsonAsync throws HttpRequestException on a non-success status and reads the body as a stream.
        var response = await httpClient.GetFromJsonAsync<ProductsResponse>(restApiSettings.Value.Products, cancellationToken);
        var res = response?.Products ?? [];
        logger.LogInformation("Fetched {Count} products", res.Count);
        return res.AsReadOnly();
    }
}
