namespace CSharpApp.Application.Categories;

public sealed class GetProductsByCategoryQueryHandler(ICategoriesService categoriesService)
    : IRequestHandler<GetProductsByCategoryQuery, IReadOnlyCollection<Product>>
{
    public async ValueTask<IReadOnlyCollection<Product>> Handle(GetProductsByCategoryQuery request, CancellationToken cancellationToken) =>
        await categoriesService.GetProductsByCategory(request.Slug, cancellationToken);
}
