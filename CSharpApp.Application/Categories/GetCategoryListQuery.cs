namespace CSharpApp.Application.Categories;

public sealed record GetCategoryListQuery : IRequest<IReadOnlyCollection<string>>;
