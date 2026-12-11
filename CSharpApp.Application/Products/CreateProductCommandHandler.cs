namespace CSharpApp.Application.Products;

public sealed class CreateProductCommandHandler(IProductsService productsService)
    : IRequestHandler<CreateProductCommand, Product>
{
    public async ValueTask<Product> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var product = new Product
        {
            Title = request.Title,
            Price = request.Price,
            Description = request.Description,
            Category = request.Category,
        };

        return await productsService.CreateProduct(product, cancellationToken);
    }
}
