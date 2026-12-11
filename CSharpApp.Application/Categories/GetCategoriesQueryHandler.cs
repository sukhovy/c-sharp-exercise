namespace CSharpApp.Application.Categories;

public sealed class GetCategoriesQueryHandler(ICategoriesService categoriesService)
    : IRequestHandler<GetCategoriesQuery, IReadOnlyCollection<Category>>
{
    public Task<IReadOnlyCollection<Category>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken) =>
        categoriesService.GetCategories(cancellationToken);
}
