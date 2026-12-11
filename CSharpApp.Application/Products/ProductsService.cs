namespace CSharpApp.Application.Products;

public class ProductsService : IProductsService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly RestApiSettings _restApiSettings;
    private readonly ILogger<ProductsService> _logger;

    public ProductsService(IHttpClientFactory httpClientFactory,
        IOptions<RestApiSettings> restApiSettings,
        ILogger<ProductsService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _restApiSettings = restApiSettings.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<Product>> GetProducts()
    {
        // Created per call: this service is a singleton, a cached client would pin its handler and miss DNS changes.
        var httpClient = _httpClientFactory.CreateClient(RestApiSettings.HttpClientName);
        // GetFromJsonAsync throws HttpRequestException on a non-success status and reads the body as a stream.
        var response = await httpClient.GetFromJsonAsync<ProductsResponse>(_restApiSettings.Products);
        var res = response?.Products ?? [];
        _logger.LogInformation("Fetched {Count} products", res.Count);
        return res.AsReadOnly();
    }
}
