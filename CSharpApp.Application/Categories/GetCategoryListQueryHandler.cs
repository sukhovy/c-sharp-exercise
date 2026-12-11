namespace CSharpApp.Application.Categories;

public sealed class GetCategoryListQueryHandler(ICategoriesService categoriesService)
    : IRequestHandler<GetCategoryListQuery, IReadOnlyCollection<string>>
{
    public async ValueTask<IReadOnlyCollection<string>> Handle(GetCategoryListQuery request, CancellationToken cancellationToken) =>
        await categoriesService.GetCategoryList(cancellationToken);
}
