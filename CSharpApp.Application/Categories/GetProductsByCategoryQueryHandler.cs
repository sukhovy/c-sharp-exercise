namespace CSharpApp.Application.Categories;

public sealed class GetProductsByCategoryQueryHandler(ICategoriesService categoriesService)
    : IRequestHandler<GetProductsByCategoryQuery, IReadOnlyCollection<Product>>
{
    public Task<IReadOnlyCollection<Product>> Handle(GetProductsByCategoryQuery request, CancellationToken cancellationToken) =>
        categoriesService.GetProductsByCategory(request.Slug, cancellationToken);
}
