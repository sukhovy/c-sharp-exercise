namespace CSharpApp.Application.Products;

public sealed class GetProductsQueryHandler(IProductsService productsService)
    : IRequestHandler<GetProductsQuery, IReadOnlyCollection<Product>>
{
    public async ValueTask<IReadOnlyCollection<Product>> Handle(GetProductsQuery request, CancellationToken cancellationToken) =>
        await productsService.GetProducts(cancellationToken);
}
