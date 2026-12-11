namespace CSharpApp.Application.Products;

public sealed record GetProductsQuery : IRequest<IReadOnlyCollection<Product>>;
