namespace CSharpApp.Api.Endpoints;

public static class ProductsEndpoints
{
    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapProductsEndpoints()
        {
            endpoints.MapGet("getproducts", async (ISender sender, CancellationToken cancellationToken) =>
                {
                    var products = await sender.Send(new GetProductsQuery(), cancellationToken);
                    return products;
                })
                .WithName("GetProducts");

            endpoints.MapGet("getproduct/{id}", async (int id, ISender sender, CancellationToken cancellationToken) =>
                {
                    var product = await sender.Send(new GetProductQuery(id), cancellationToken);
                    return product is null ? Results.NotFound() : Results.Ok(product);
                })
                .WithName("GetProduct");

            endpoints.MapPost("createproduct", async (CreateProductCommand command, ISender sender, CancellationToken cancellationToken) =>
                {
                    var product = await sender.Send(command, cancellationToken);
                    // No Location header: the upstream API only simulates the write, so the new product cannot be read back.
                    return Results.Created((string?)null, product);
                })
                .WithName("CreateProduct");
        }
    }
}
