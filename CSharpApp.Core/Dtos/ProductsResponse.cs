namespace CSharpApp.Core.Dtos;

/// <summary>Paged envelope returned by dummyjson list endpoints.</summary>
public sealed record ProductsResponse
{
    [JsonPropertyName("products")]
    public List<Product> Products { get; init; } = [];

    [JsonPropertyName("total")]
    public int Total { get; init; }

    [JsonPropertyName("skip")]
    public int Skip { get; init; }

    [JsonPropertyName("limit")]
    public int Limit { get; init; }
}
