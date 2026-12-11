namespace CSharpApp.Application.Categories;

public sealed class GetCategoriesQueryHandler(ICategoriesService categoriesService)
    : IRequestHandler<GetCategoriesQuery, IReadOnlyCollection<Category>>
{
    public async ValueTask<IReadOnlyCollection<Category>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken) =>
        await categoriesService.GetCategories(cancellationToken);
}
