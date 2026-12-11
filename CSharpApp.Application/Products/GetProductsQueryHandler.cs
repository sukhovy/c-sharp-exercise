namespace CSharpApp.Application.Products;

public sealed class GetProductsQueryHandler(IProductsService productsService)
    : IRequestHandler<GetProductsQuery, IReadOnlyCollection<Product>>
{
    public Task<IReadOnlyCollection<Product>> Handle(GetProductsQuery request, CancellationToken cancellationToken) =>
        productsService.GetProducts(cancellationToken);
}
