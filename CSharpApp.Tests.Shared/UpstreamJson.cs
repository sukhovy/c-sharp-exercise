namespace CSharpApp.Tests.Shared;

/// <summary>Response bodies in the shape the upstream API returns them.</summary>
internal static class UpstreamJson
{
    /// <summary>
    /// Serves both auth calls, because the stub answers every request with one body: it has the
    /// accessToken of the login response and the fields of the profile.
    /// </summary>
    public const string AuthUser = """
        {
          "id": 1,
          "username": "emilys",
          "email": "emily.johnson@x.dummyjson.com",
          "firstName": "Emily",
          "lastName": "Johnson",
          "accessToken": "test-access-token"
        }
        """;

    public const string Categories = """
        [
          { "slug": "beauty", "name": "Beauty", "url": "https://dummyjson.com/products/category/beauty" },
          { "slug": "fragrances", "name": "Fragrances", "url": "https://dummyjson.com/products/category/fragrances" }
        ]
        """;

    public const string CategoryList = """["beauty", "fragrances"]""";

    public const string Product = """
        {
          "id": 1,
          "title": "Essence Mascara Lash Princess",
          "price": 9.99,
          "images": ["https://cdn.example.test/1/1.webp"]
        }
        """;

    public const string Products = """
        {
          "products": [
            {
              "id": 1,
              "title": "Essence Mascara Lash Princess",
              "price": 9.99,
              "images": ["https://cdn.example.test/1/1.webp", "https://cdn.example.test/1/2.webp"]
            },
            {
              "id": 2,
              "title": "Eyeshadow Palette with Mirror",
              "price": 19.99
            }
          ],
          "total": 194,
          "skip": 0,
          "limit": 2
        }
        """;
}
