using System.Text.Json;
using CSharpApp.Core.Dtos;
using CSharpApp.Tests.Shared;
using Xunit;

namespace CSharpApp.Core.UnitTests;

public sealed class DtoSerializationTests
{
    // Checks that images are read from the upstream JSON.
    // They used to be always empty: Product.Images had no setter, so the deserializer skipped it.
    [Fact]
    public void Product_ReadsImages()
    {
        var product = JsonSerializer.Deserialize<ProductsResponse>(UpstreamJson.Products)!.Products[0];

        Assert.Equal(
            ["https://cdn.example.test/1/1.webp", "https://cdn.example.test/1/2.webp"],
            product.Images);
    }
}
