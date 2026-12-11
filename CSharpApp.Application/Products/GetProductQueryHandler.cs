namespace CSharpApp.Application.Products;

public sealed class GetProductQueryHandler(IProductsService productsService)
    : IRequestHandler<GetProductQuery, Product?>
{
    public Task<Product?> Handle(GetProductQuery request, CancellationToken cancellationToken) =>
        productsService.GetProduct(request.Id, cancellationToken);
}
