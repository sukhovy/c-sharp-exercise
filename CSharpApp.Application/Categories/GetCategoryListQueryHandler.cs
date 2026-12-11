namespace CSharpApp.Application.Categories;

public sealed class GetCategoryListQueryHandler(ICategoriesService categoriesService)
    : IRequestHandler<GetCategoryListQuery, IReadOnlyCollection<string>>
{
    public Task<IReadOnlyCollection<string>> Handle(GetCategoryListQuery request, CancellationToken cancellationToken) =>
        categoriesService.GetCategoryList(cancellationToken);
}
