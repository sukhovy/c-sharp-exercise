namespace CSharpApp.Application.Categories;

public sealed record GetCategoriesQuery : IRequest<IReadOnlyCollection<Category>>;
