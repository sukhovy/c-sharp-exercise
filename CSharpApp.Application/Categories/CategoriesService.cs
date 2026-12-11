namespace CSharpApp.Application.Categories;

public sealed class CategoriesService(
    IHttpClientFactory httpClientFactory,
    IOptions<RestApiSettings> restApiSettings) : ICategoriesService
{
    public async Task<IReadOnlyCollection<Category>> GetCategories(CancellationToken cancellationToken)
    {
        var httpClient = CreateClient();
        var categories = await httpClient.GetFromJsonAsync<List<Category>>(restApiSettings.Value.Categories, cancellationToken) ?? [];
        return categories.AsReadOnly();
    }

    public async Task<IReadOnlyCollection<string>> GetCategoryList(CancellationToken cancellationToken)
    {
        var httpClient = CreateClient();
        var names = await httpClient.GetFromJsonAsync<List<string>>(restApiSettings.Value.CategoryList, cancellationToken) ?? [];
        return names.AsReadOnly();
    }

    public async Task<IReadOnlyCollection<Product>> GetProductsByCategory(string slug, CancellationToken cancellationToken)
    {
        var httpClient = CreateClient();
        // The slug comes from the caller, so it is escaped. limit=0 asks the upstream API for all products, not the first page.
        var path = $"{restApiSettings.Value.ProductsByCategory}/{Uri.EscapeDataString(slug)}?limit=0";
        var response = await httpClient.GetFromJsonAsync<ProductsResponse>(path, cancellationToken);
        var products = response?.Products ?? [];
        return products.AsReadOnly();
    }

    // Created per call: this service is a singleton, a cached client would pin its handler and miss DNS changes.
    private HttpClient CreateClient() => httpClientFactory.CreateClient(RestApiSettings.HttpClientName);
}
