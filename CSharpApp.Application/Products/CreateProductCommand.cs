namespace CSharpApp.Application.Products;

public sealed record CreateProductCommand : IRequest<Product>
{
    [Required]
    public string? Title { get; init; }

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "The Price field must be greater than 0.")]
    public decimal? Price { get; init; }

    public string? Description { get; init; }

    public string? Category { get; init; }
}
