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
        var response = await httpClient.GetAsync(_restApiSettings.Products);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        var res = JsonSerializer.Deserialize<ProductsResponse>(content)?.Products ?? [];
        foreach (var _ in res)
        {
            _logger.LogInformation($"Fetched : {res.Count} number of products");
        }
        return res.AsReadOnly();
    }
}
