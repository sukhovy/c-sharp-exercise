namespace CSharpApp.Application.Products;

public sealed record GetProductQuery(int Id) : IRequest<Product?>;
