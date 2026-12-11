namespace CSharpApp.Application.Categories;

public sealed record GetProductsByCategoryQuery(string Slug) : IRequest<IReadOnlyCollection<Product>>;
