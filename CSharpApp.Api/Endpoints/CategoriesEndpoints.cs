namespace CSharpApp.Api.Endpoints;

public static class CategoriesEndpoints
{
    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapCategoriesEndpoints()
        {
            endpoints.MapGet("getcategories", async (ISender sender, CancellationToken cancellationToken) =>
                {
                    var categories = await sender.Send(new GetCategoriesQuery(), cancellationToken);
                    return categories;
                })
                .WithName("GetCategories");

            endpoints.MapGet("getcategorylist", async (ISender sender, CancellationToken cancellationToken) =>
                {
                    var names = await sender.Send(new GetCategoryListQuery(), cancellationToken);
                    return names;
                })
                .WithName("GetCategoryList");

            endpoints.MapGet("getproductsbycategory/{slug}", async (string slug, ISender sender, CancellationToken cancellationToken) =>
                {
                    var products = await sender.Send(new GetProductsByCategoryQuery(slug), cancellationToken);
                    return products;
                })
                .WithName("GetProductsByCategory");
        }
    }
}
