namespace CSharpApp.Application.Products;

public sealed class GetProductQueryHandler(IProductsService productsService)
    : IRequestHandler<GetProductQuery, Product?>
{
    public async ValueTask<Product?> Handle(GetProductQuery request, CancellationToken cancellationToken) =>
        await productsService.GetProduct(request.Id, cancellationToken);
}
